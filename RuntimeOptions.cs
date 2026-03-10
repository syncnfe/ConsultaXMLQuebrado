using System;
using System.Collections.Generic;

namespace ReprocessaNFCom62
{
    internal sealed class RuntimeOptions
    {
        public bool BuscaAutomatica { get; private set; }
        public string Cnpj { get; private set; }
        public IReadOnlyList<long> NumerosNF { get; private set; }
        public string ConnectionString { get; private set; }

        private RuntimeOptions()
        {
        }

        public static RuntimeOptions FromArgsOrPrompt(string[] args)
        {
            string cnpj;
            List<long> numeros;

            if (args != null && args.Length > 0 && IsYes(args[0]))
            {
                string csAuto = (args.Length >= 2 && !string.IsNullOrWhiteSpace(args[1]))
                    ? args[1]
                    : AppSettings.DefaultConnectionString;

                return new RuntimeOptions
                {
                    BuscaAutomatica = true,
                    ConnectionString = csAuto,
                    NumerosNF = new List<long>()
                };
            }

            if (args != null && args.Length >= 2)
            {
                cnpj = StringUtils.OnlyDigits(args[0]);
                if (string.IsNullOrWhiteSpace(cnpj))
                {
                    return null;
                }

                if (!TryParseNumerosNF(args[1], out numeros))
                {
                    return null;
                }

                string cs = (args.Length >= 3 && !string.IsNullOrWhiteSpace(args[2]))
                    ? args[2]
                    : AppSettings.DefaultConnectionString;

                return new RuntimeOptions
                {
                    BuscaAutomatica = false,
                    Cnpj = cnpj,
                    NumerosNF = numeros,
                    ConnectionString = cs
                };
            }

            Console.Write("Buscar CNPJ e nNF automaticamente pelos XMLs? (S/N): ");
            string modo = Console.ReadLine();
            if (IsYes(modo))
            {
                return new RuntimeOptions
                {
                    BuscaAutomatica = true,
                    ConnectionString = AppSettings.DefaultConnectionString,
                    NumerosNF = new List<long>()
                };
            }

            if (!IsNo(modo))
            {
                return null;
            }

            Console.Write("CNPJ (somente numeros): ");
            cnpj = StringUtils.OnlyDigits(Console.ReadLine());
            if (string.IsNullOrWhiteSpace(cnpj))
            {
                return null;
            }

            Console.Write("Numero NF (nNF, separados por ','): ");
            if (!TryParseNumerosNF(Console.ReadLine(), out numeros))
            {
                return null;
            }

            return new RuntimeOptions
            {
                BuscaAutomatica = false,
                Cnpj = cnpj,
                NumerosNF = numeros,
                ConnectionString = AppSettings.DefaultConnectionString
            };
        }

        private static bool TryParseNumerosNF(string input, out List<long> numeros)
        {
            numeros = null;

            if (string.IsNullOrWhiteSpace(input))
            {
                return false;
            }

            var lista = new List<long>();
            foreach (string parte in input.Split(new[] { ',' }, StringSplitOptions.RemoveEmptyEntries))
            {
                string valor = parte.Trim();
                if (!long.TryParse(valor, out long numero) || numero <= 0)
                {
                    return false;
                }

                if (!lista.Contains(numero))
                {
                    lista.Add(numero);
                }
            }

            if (lista.Count == 0)
            {
                return false;
            }

            numeros = lista;
            return true;
        }

        private static bool IsYes(string value)
        {
            if (string.IsNullOrWhiteSpace(value))
            {
                return false;
            }

            string v = value.Trim();
            return string.Equals(v, "S", StringComparison.OrdinalIgnoreCase)
                || string.Equals(v, "SIM", StringComparison.OrdinalIgnoreCase)
                || string.Equals(v, "Y", StringComparison.OrdinalIgnoreCase)
                || string.Equals(v, "YES", StringComparison.OrdinalIgnoreCase);
        }

                private static bool IsNo(string value)
        {
            if (string.IsNullOrWhiteSpace(value))
            {
                return false;
            }

            string v = value.Trim();
            return string.Equals(v, "N", StringComparison.OrdinalIgnoreCase)
                || string.Equals(v, "NAO", StringComparison.OrdinalIgnoreCase)
                || string.Equals(v, "NO", StringComparison.OrdinalIgnoreCase);
        }
    }
}
