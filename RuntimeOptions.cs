using System;

namespace ReprocessaNFCom62
{
    internal sealed class RuntimeOptions
    {
        public string Cnpj { get; private set; }
        public long NumeroNF { get; private set; }
        public string ConnectionString { get; private set; }

        private RuntimeOptions()
        {
        }

        public static RuntimeOptions FromArgsOrPrompt(string[] args)
        {
            string cnpj;
            long numero;

            if (args != null && args.Length >= 2)
            {
                cnpj = StringUtils.OnlyDigits(args[0]);
                if (string.IsNullOrWhiteSpace(cnpj))
                {
                    return null;
                }

                if (!long.TryParse(args[1], out numero))
                {
                    return null;
                }

                string cs = (args.Length >= 3 && !string.IsNullOrWhiteSpace(args[2]))
                    ? args[2]
                    : AppSettings.DefaultConnectionString;

                return new RuntimeOptions
                {
                    Cnpj = cnpj,
                    NumeroNF = numero,
                    ConnectionString = cs
                };
            }

            Console.Write("CNPJ (somente numeros): ");
            cnpj = StringUtils.OnlyDigits(Console.ReadLine());
            if (string.IsNullOrWhiteSpace(cnpj))
            {
                return null;
            }

            Console.Write("Numero NF (nNF): ");
            if (!long.TryParse(Console.ReadLine(), out numero))
            {
                return null;
            }

            return new RuntimeOptions
            {
                Cnpj = cnpj,
                NumeroNF = numero,
                ConnectionString = AppSettings.DefaultConnectionString
            };
        }
    }
}
