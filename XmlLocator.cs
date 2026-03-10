using System;
using System.Collections.Generic;
using System.IO;
using System.Linq;
using System.Xml.Linq;

namespace ReprocessaNFCom62
{
    internal static class XmlLocator
    {
        public static XmlLocateResult FindByFileName(string cnpj, long numeroNF)
        {
            cnpj = StringUtils.OnlyDigits(cnpj);
            var logs = new List<string>();

            XmlLocateResult r0 = FindInBase(AppSettings.XmlsBasePath, "XMLS", cnpj, numeroNF);
            logs.Add(r0.Message);
            if (r0.Found)
            {
                r0.Message = string.Join(" | ", logs);
                return r0;
            }

            XmlLocateResult r1 = FindInBase(AppSettings.GuardaBasePath, "GUARDA", cnpj, numeroNF);
            logs.Add(r1.Message);
            if (r1.Found)
            {
                r1.Message = string.Join(" | ", logs);
                return r1;
            }

            XmlLocateResult r2 = FindInBase(AppSettings.TempBasePath, "TEMP", cnpj, numeroNF);
            logs.Add(r2.Message);
            r2.Message = string.Join(" | ", logs);
            return r2;
        }

        private static XmlLocateResult FindInBase(string basePath, string label, string cnpj, long numeroNF)
        {
            var result = new XmlLocateResult
            {
                Found = false,
                FilePath = null,
                Source = label,
                Message = null
            };

            string pasta = Path.Combine(basePath, cnpj);
            if (!Directory.Exists(pasta))
            {
                result.Message = "Pasta nao existe: " + pasta;
                return result;
            }

            try
            {
                var jaVerificados = new HashSet<string>(StringComparer.OrdinalIgnoreCase);

                foreach (string pattern in AppSettings.XmlNamePatterns)
                {
                    foreach (string arquivo in Directory.EnumerateFiles(pasta, pattern, SearchOption.AllDirectories))
                    {
                        jaVerificados.Add(arquivo);

                        if (IsMatchByNumeroNF(arquivo, numeroNF) || IsMatchByXmlContent(arquivo, cnpj, numeroNF))
                        {
                            result.Found = true;
                            result.FilePath = arquivo;
                            result.Message = "Encontrado em " + label;
                            return result;
                        }
                    }
                }

                // Fallback: alguns ambientes gravam XML com nome fora dos padrões esperados.
                // Neste caso, varre todos os .xml restantes e valida pelo conteúdo (nNF/CNPJ).
                foreach (string arquivo in Directory.EnumerateFiles(pasta, "*.xml", SearchOption.AllDirectories))
                {
                    if (jaVerificados.Contains(arquivo))
                    {
                        continue;
                    }

                    if (IsMatchByXmlContent(arquivo, cnpj, numeroNF))
                    {
                        result.Found = true;
                        result.FilePath = arquivo;
                        result.Message = "Encontrado em " + label + " (fallback por conteudo XML)";
                        return result;
                    }
                }

                result.Message = "Nao encontrado em " + label;
                return result;
            }
            catch (Exception ex)
            {
                result.Message = "Erro ao varrer " + label + ": " + ex.Message;
                return result;
            }
        }

        private static bool IsMatchByNumeroNF(string filePath, long numeroNF)
        {
            if (TryExtractNumeroNFFromFileName(filePath, out long extraido))
            {
                return extraido == numeroNF;
            }

            string padded10 = numeroNF.ToString().PadLeft(10, '0');
            return filePath.IndexOf(padded10, StringComparison.Ordinal) >= 0;
        }

        private static bool TryExtractNumeroNFFromFileName(string filePath, out long numeroNF)
        {
            numeroNF = 0;

            string nome = Path.GetFileNameWithoutExtension(filePath);
            if (string.IsNullOrWhiteSpace(nome))
            {
                return false;
            }

            int idx = nome.IndexOf('_');
            if (idx < 0 || idx >= nome.Length - 1)
            {
                return false;
            }

            string keyPart = nome.Substring(idx + 1);
            keyPart = new string(keyPart.Where(char.IsDigit).ToArray());

            // AppSettings.NFComKeyNnfStart está em base 1 (posição humana na chave).
            // Subtrai 1 para usar no Substring (base 0).
            int start = AppSettings.NFComKeyNnfStart - 1;
            int len = AppSettings.NFComKeyNnfLength;

            if (start < 0 || keyPart.Length < start + len)
            {
                return false;
            }

            string nnfStr = keyPart.Substring(start, len);
            return long.TryParse(nnfStr, out numeroNF);
        }

        private static bool IsMatchByXmlContent(string filePath, string cnpj, long numeroNF)
        {
            try
            {
                XDocument doc = XDocument.Load(filePath);

                XElement ide = doc.Descendants().FirstOrDefault(x => x.Name.LocalName == "ide");
                if (ide == null)
                {
                    return false;
                }

                XElement nNfNode = ide.Elements().FirstOrDefault(x => x.Name.LocalName == "nNF");
                if (nNfNode == null || !long.TryParse(nNfNode.Value, out long nNfXml) || nNfXml != numeroNF)
                {
                    return false;
                }

                XElement emit = doc.Descendants().FirstOrDefault(x => x.Name.LocalName == "emit");
                XElement cnpjNode = emit?.Elements().FirstOrDefault(x => x.Name.LocalName == "CNPJ");
                if (cnpjNode == null)
                {
                    return true;
                }

                string cnpjXml = StringUtils.OnlyDigits(cnpjNode.Value);
                return string.Equals(cnpjXml, cnpj, StringComparison.Ordinal);
            }
            catch
            {
                return false;
            }
        }
    }
}
