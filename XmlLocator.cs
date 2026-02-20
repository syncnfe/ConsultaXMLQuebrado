using System;
using System.IO;
using System.Linq;

namespace ReprocessaNFCom62
{
    internal static class XmlLocator
    {
        public static XmlLocateResult FindByFileName(string cnpj, long numeroNF)
        {
            cnpj = StringUtils.OnlyDigits(cnpj);

            XmlLocateResult r1 = FindInBase(AppSettings.GuardaBasePath, "GUARDA", cnpj, numeroNF);
            if (r1.Found)
            {
                return r1;
            }

            XmlLocateResult r2 = FindInBase(AppSettings.TempBasePath, "TEMP", cnpj, numeroNF);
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
                foreach (string pattern in AppSettings.XmlNamePatterns)
                {
                    foreach (string arquivo in Directory.EnumerateFiles(pasta, pattern, SearchOption.AllDirectories))
                    {
                        if (IsMatchByNumeroNF(arquivo, numeroNF))
                        {
                            result.Found = true;
                            result.FilePath = arquivo;
                            result.Message = "Encontrado em " + label;
                            return result;
                        }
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

            int start = AppSettings.NFComKeyNnfStart;
            int len = AppSettings.NFComKeyNnfLength;

            if (keyPart.Length < start + len)
            {
                return false;
            }

            string nnfStr = keyPart.Substring(start, len);
            return long.TryParse(nnfStr, out numeroNF);
        }
    }
}
