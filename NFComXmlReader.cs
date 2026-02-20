using System;
using System.Linq;
using System.Xml.Linq;

namespace ReprocessaNFCom62
{
    internal static class NFComXmlReader
    {
        public static NFComXmlPayload Read(string xmlPath)
        {
            XDocument doc = XDocument.Load(xmlPath);
            XNamespace ns = "http://www.portalfiscal.inf.br/nfcom";

            XElement ide = doc.Descendants(ns + "ide").FirstOrDefault();
            int tpAmb = SafeInt(ide?.Element(ns + "tpAmb")?.Value, 1);
            int serie = SafeInt(ide?.Element(ns + "serie")?.Value, 0);
            long nnf = SafeLong(ide?.Element(ns + "nNF")?.Value, 0);
            string verProc = ide?.Element(ns + "verProc")?.Value;

            XElement infProt = doc.Descendants(ns + "infProt").FirstOrDefault();
            string chave = infProt?.Element(ns + "chNFCom")?.Value;
            string nProt = infProt?.Element(ns + "nProt")?.Value;
            int? cStat = SafeNullableInt(infProt?.Element(ns + "cStat")?.Value);
            string xMotivo = infProt?.Element(ns + "xMotivo")?.Value;
            DateTime? dhRec = SafeNullableDateTime(infProt?.Element(ns + "dhRecbto")?.Value);

            string qr = doc.Descendants(ns + "qrCodNFCom").FirstOrDefault()?.Value;
            bool aprovada = cStat.HasValue && cStat.Value == 100;

            return new NFComXmlPayload
            {
                Chave = chave,
                NumeroProtocolo = nProt,
                StatusProtocolo = cStat,
                MotivoProtocolo = xMotivo,
                DataAprovacao = dhRec,
                Aprovada = aprovada,
                QrCodeUrl = qr,
                VersaoProc = verProc,
                TipoAmbiente = tpAmb,
                Serie = serie,
                NumeroNF = nnf
            };
        }

        private static int SafeInt(string s, int def)
        {
            return int.TryParse(s, out int v) ? v : def;
        }

        private static long SafeLong(string s, long def)
        {
            return long.TryParse(s, out long v) ? v : def;
        }

        private static int? SafeNullableInt(string s)
        {
            return int.TryParse(s, out int v) ? (int?)v : null;
        }

        private static DateTime? SafeNullableDateTime(string s)
        {
            return DateTime.TryParse(s, out DateTime dt) ? (DateTime?)dt : null;
        }
    }
}
