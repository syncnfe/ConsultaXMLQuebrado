using System;
using System.Collections.Generic;
using System.Globalization;
using System.IO;
using System.Linq;
using System.Xml.Linq;

namespace ReprocessaNFCom62
{
    internal static class NFComProtocolRecovery
    {
        private sealed class ProtocolData
        {
            public string SourceFilePath { get; set; }
            public string Chave { get; set; }
            public string NumeroProtocolo { get; set; }
            public int? StatusProtocolo { get; set; }
            public string MotivoProtocolo { get; set; }
            public DateTime? DataAprovacao { get; set; }
            public string TpAmb { get; set; }
            public string VerAplic { get; set; }
            public string DigVal { get; set; }
        }

        public static bool IsProtocolMissing(NFComXmlPayload payload)
        {
            return payload == null
                || string.IsNullOrWhiteSpace(payload.NumeroProtocolo)
                || !payload.StatusProtocolo.HasValue;
        }

        public static ErrorComando RecoverFromGuardaAndCopyToXmls(string cnpj, string locatedXmlPath, NFComXmlPayload payload)
        {
            if (payload == null)
            {
                return ErrorComando.Fail("Payload do XML nao foi informado.");
            }

            string baseDir = Path.GetDirectoryName(locatedXmlPath);
            if (string.IsNullOrWhiteSpace(baseDir) || !Directory.Exists(baseDir))
            {
                return ErrorComando.Fail("Diretorio do XML na GUARDA nao encontrado.");
            }

            ErrorComando load = TryLoadAuthorizedProtocol(baseDir, out ProtocolData protocol);
            if (!load.Success)
            {
                return load;
            }

            if (string.IsNullOrWhiteSpace(protocol.Chave))
            {
                return ErrorComando.Fail("Protocolo localizado sem chave chNFCom. Sincronizacao nao realizada.");
            }

            payload.Chave = FirstNotEmpty(payload.Chave, protocol.Chave);
            payload.NumeroProtocolo = protocol.NumeroProtocolo;
            payload.StatusProtocolo = protocol.StatusProtocolo;
            payload.MotivoProtocolo = protocol.MotivoProtocolo;
            payload.DataAprovacao = protocol.DataAprovacao;
            payload.Aprovada = protocol.StatusProtocolo.HasValue && protocol.StatusProtocolo.Value == 100;

            string nfcomXmlPath = FindNfcomXmlInDirectory(baseDir, protocol.Chave);
            if (string.IsNullOrWhiteSpace(nfcomXmlPath))
            {
                return ErrorComando.Fail(
                    "Nao foi encontrado arquivo nfcom_*.xml no diretorio com a mesma chave do protocolo (" + protocol.Chave + ").");
            }

            if (!TryExtractChaveFromNfcomFile(nfcomXmlPath, out string chaveNfcom)
                || !string.Equals(chaveNfcom, protocol.Chave, StringComparison.Ordinal))
            {
                return ErrorComando.Fail(
                    "Chave do arquivo NFCom diverge da chave do protocolo. NFCom="
                    + (chaveNfcom ?? "(nao identificada)")
                    + " | Protocolo=" + protocol.Chave);
            }

            ErrorComando patch = AddProtocolToNfcomXml(nfcomXmlPath, protocol);
            if (!patch.Success)
            {
                return patch;
            }

            string cnpjDigits = StringUtils.OnlyDigits(cnpj);
            string destinoDir = Path.Combine(AppSettings.XmlsBasePath, cnpjDigits);
            Directory.CreateDirectory(destinoDir);

            string destino = Path.Combine(destinoDir, Path.GetFileName(nfcomXmlPath));
            File.Copy(nfcomXmlPath, destino, true);

            return ErrorComando.Ok(
                "Protocolo autorizado recuperado de " + Path.GetFileName(protocol.SourceFilePath)
                + ", XML atualizado e copiado para XMLS.");
        }

        private static ErrorComando TryLoadAuthorizedProtocol(string baseDir, out ProtocolData protocol)
        {
            protocol = null;

            List<string> primarios = Directory
                .EnumerateFiles(baseDir, "*.xml", SearchOption.TopDirectoryOnly)
                .Where(IsPrimaryProtocolFileName)
                .OrderBy(x => x, StringComparer.OrdinalIgnoreCase)
                .ToList();

            foreach (string arquivo in primarios)
            {
                if (TryReadProtocolData(arquivo, out ProtocolData lido)
                    && lido.StatusProtocolo.HasValue
                    && lido.StatusProtocolo.Value == 100
                    && !string.IsNullOrWhiteSpace(lido.NumeroProtocolo))
                {
                    protocol = lido;
                    return ErrorComando.Ok("OK");
                }
            }

            List<string> secundarios = Directory
                .EnumerateFiles(baseDir, "*.xml", SearchOption.TopDirectoryOnly)
                .Where(IsSecondaryProtocolFileName)
                .OrderBy(x => x, StringComparer.OrdinalIgnoreCase)
                .ToList();

            foreach (string arquivo in secundarios)
            {
                if (TryReadProtocolData(arquivo, out ProtocolData lido)
                    && lido.StatusProtocolo.HasValue
                    && lido.StatusProtocolo.Value == 100
                    && !string.IsNullOrWhiteSpace(lido.NumeroProtocolo))
                {
                    protocol = lido;
                    return ErrorComando.Ok("OK");
                }
            }

            return ErrorComando.Fail(
                "XML na GUARDA sem protocolo. Nao foi encontrado protocolo autorizado (cStat=100) em arquivo protocolo_* ou protocolo_consultanfcom* no mesmo diretorio.");
        }

        private static bool IsPrimaryProtocolFileName(string filePath)
        {
            string nome = Path.GetFileName(filePath);
            return nome.StartsWith("protocolo_", StringComparison.OrdinalIgnoreCase)
                && !nome.StartsWith("protocolo_consultanfcom", StringComparison.OrdinalIgnoreCase);
        }

        private static bool IsSecondaryProtocolFileName(string filePath)
        {
            string nome = Path.GetFileName(filePath);
            return nome.StartsWith("protocolo_consultanfcom", StringComparison.OrdinalIgnoreCase)
                || nome.StartsWith("protocolo_consultancom", StringComparison.OrdinalIgnoreCase);
        }

        private static string FindNfcomXmlInDirectory(string baseDir, string chaveEsperada)
        {
            foreach (string arquivo in Directory.EnumerateFiles(baseDir, "*.xml", SearchOption.TopDirectoryOnly))
            {
                string nome = Path.GetFileName(arquivo);
                if (!nome.StartsWith("nfcom_", StringComparison.OrdinalIgnoreCase))
                {
                    continue;
                }

                if (TryExtractChaveFromNfcomFile(arquivo, out string chaveNfcom)
                    && string.Equals(chaveNfcom, chaveEsperada, StringComparison.Ordinal))
                {
                    return arquivo;
                }
            }

            return null;
        }

        private static ErrorComando AddProtocolToNfcomXml(string xmlPath, ProtocolData protocol)
        {
            try
            {
                XDocument doc = XDocument.Load(xmlPath);
                XElement root = doc.Root;
                if (root == null)
                {
                    return ErrorComando.Fail("XML NFCom invalido para adicionar protocolo: sem elemento raiz.");
                }

                if (doc.Descendants().Any(x => x.Name.LocalName == "infProt"))
                {
                    return ErrorComando.Ok("XML ja continha infProt.");
                }

                XNamespace ns = root.Name.Namespace;
                XElement infProt = new XElement(ns + "infProt",
                    CreateElementIfNotEmpty(ns, "tpAmb", protocol.TpAmb),
                    CreateElementIfNotEmpty(ns, "verAplic", protocol.VerAplic),
                    CreateElementIfNotEmpty(ns, "chNFCom", protocol.Chave),
                    CreateElementIfNotEmpty(ns, "dhRecbto", protocol.DataAprovacao?.ToString("yyyy-MM-ddTHH:mm:sszzz", CultureInfo.InvariantCulture)),
                    CreateElementIfNotEmpty(ns, "nProt", protocol.NumeroProtocolo),
                    CreateElementIfNotEmpty(ns, "digVal", protocol.DigVal),
                    CreateElementIfNotEmpty(ns, "cStat", protocol.StatusProtocolo.HasValue ? protocol.StatusProtocolo.Value.ToString(CultureInfo.InvariantCulture) : null),
                    CreateElementIfNotEmpty(ns, "xMotivo", protocol.MotivoProtocolo));

                XElement protNFCom = new XElement(ns + "protNFCom", infProt);
                root.Add(protNFCom);
                doc.Save(xmlPath);
                return ErrorComando.Ok("OK");
            }
            catch (Exception ex)
            {
                return ErrorComando.Fail("Falha ao adicionar protocolo no XML NFCom: " + ex.Message);
            }
        }

        private static XElement CreateElementIfNotEmpty(XNamespace ns, string elementName, string value)
        {
            return string.IsNullOrWhiteSpace(value) ? null : new XElement(ns + elementName, value);
        }

        private static string FirstNotEmpty(string first, string second)
        {
            return string.IsNullOrWhiteSpace(first) ? second : first;
        }

        private static bool TryReadProtocolData(string xmlPath, out ProtocolData data)
        {
            data = null;
            try
            {
                XDocument doc = XDocument.Load(xmlPath);
                XElement infProt = doc.Descendants().FirstOrDefault(x => x.Name.LocalName == "infProt");
                if (infProt == null)
                {
                    return false;
                }

                data = new ProtocolData
                {
                    SourceFilePath = xmlPath,
                    Chave = GetChildValue(infProt, "chNFCom"),
                    NumeroProtocolo = GetChildValue(infProt, "nProt"),
                    StatusProtocolo = ToNullableInt(GetChildValue(infProt, "cStat")),
                    MotivoProtocolo = GetChildValue(infProt, "xMotivo"),
                    DataAprovacao = ToNullableDateTime(GetChildValue(infProt, "dhRecbto")),
                    TpAmb = GetChildValue(infProt, "tpAmb"),
                    VerAplic = GetChildValue(infProt, "verAplic"),
                    DigVal = GetChildValue(infProt, "digVal")
                };
                return true;
            }
            catch
            {
                return false;
            }
        }

        private static bool TryExtractChaveFromNfcomFile(string xmlPath, out string chave)
        {
            chave = null;

            string nome = Path.GetFileNameWithoutExtension(xmlPath);
            if (!string.IsNullOrWhiteSpace(nome))
            {
                int idx = nome.IndexOf('_');
                if (idx >= 0 && idx < nome.Length - 1)
                {
                    string digitosNome = new string(nome.Substring(idx + 1).Where(char.IsDigit).ToArray());
                    if (digitosNome.Length >= 44)
                    {
                        chave = digitosNome.Substring(0, 44);
                        return true;
                    }
                }
            }

            try
            {
                XDocument doc = XDocument.Load(xmlPath);
                XElement infNfCom = doc.Descendants().FirstOrDefault(x => x.Name.LocalName == "infNFCom");
                string id = infNfCom?.Attribute("Id")?.Value;
                if (string.IsNullOrWhiteSpace(id))
                {
                    return false;
                }

                string semPrefixo = id.StartsWith("NFCom", StringComparison.OrdinalIgnoreCase)
                    ? id.Substring(5)
                    : id;
                string digitos = new string(semPrefixo.Where(char.IsDigit).ToArray());
                if (digitos.Length < 44)
                {
                    return false;
                }

                chave = digitos.Substring(0, 44);
                return true;
            }
            catch
            {
                return false;
            }
        }

        private static string GetChildValue(XElement parent, string childName)
        {
            return parent.Elements().FirstOrDefault(x => x.Name.LocalName == childName)?.Value;
        }

        private static int? ToNullableInt(string value)
        {
            return int.TryParse(value, out int parsed) ? parsed : null;
        }

        private static DateTime? ToNullableDateTime(string value)
        {
            return DateTime.TryParse(value, out DateTime parsed) ? parsed : null;
        }
    }
}
