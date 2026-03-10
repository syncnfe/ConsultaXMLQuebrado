using System;

namespace ReprocessaNFCom62
{
    internal static class Program
    {
        private static int Main(string[] args)
        {
            try
            {
                Console.WriteLine("=====================================");
                Console.WriteLine("  REPROCESSADOR NFCom 62 (Envio)");
                Console.WriteLine("=====================================");
                Console.WriteLine();

                RuntimeOptions options = RuntimeOptions.FromArgsOrPrompt(args);

                if (options == null)
                {
                    Console.WriteLine("Parametros invalidos.");
                    return 2;
                }

                var service = new NFComEnvioSyncService(options.ConnectionString);
                ErrorComando result = options.BuscaAutomatica
                    ? service.PreprocessarAutomatico()
                    : service.Preprocessar(options.Cnpj, options.NumerosNF);

                Console.WriteLine();
                if (!result.Success)
                {
                    Console.WriteLine("FALHA: " + result.Mensagem);
                    return 1;
                }

                Console.WriteLine("OK: " + result.Mensagem);
                return 0;
            }
            catch (Exception ex)
            {
                Console.WriteLine("ERRO INESPERADO: " + ex.Message);
                return 99;
            }
            finally
            {
                if (!Console.IsInputRedirected)
                {
                    Console.WriteLine();
                    Console.WriteLine("(Pressione qualquer tecla para sair)");
                    try
                    {
                        Console.ReadKey();
                    }
                    catch
                    {
                    }
                }
            }
        }
    }
}
