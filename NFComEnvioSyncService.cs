using System;
using System.Collections.Generic;
using System.Linq;

namespace ReprocessaNFCom62
{
    internal sealed class NFComEnvioSyncService
    {
        private readonly NFModelo62Repository _repo;

        public NFComEnvioSyncService(string connectionString)
        {
            _repo = new NFModelo62Repository(connectionString);
        }

        public ErrorComando Processar(string cnpj, long numeroNF)
        {
            cnpj = StringUtils.OnlyDigits(cnpj);

            XmlLocateResult locate = XmlLocator.FindByFileName(cnpj, numeroNF);
            if (!locate.Found)
            {
                return ErrorComando.Fail("XML nao localizado. Detalhe: " + locate.Message);
            }

            Console.WriteLine(locate.Message);
            Console.WriteLine("XML: " + locate.FilePath);

            NFComXmlPayload payload;
            try
            {
                payload = NFComXmlReader.Read(locate.FilePath);
            }
            catch (Exception ex)
            {
                return ErrorComando.Fail("Falha ao ler XML: " + ex.Message);
            }

            if (payload.NumeroNF > 0 && payload.NumeroNF != numeroNF)
            {
                Console.WriteLine("ATENCAO: nNF do XML (" + payload.NumeroNF + ") difere do informado (" + numeroNF + ").");
            }

            if (NFComProtocolRecovery.IsProtocolMissing(payload))
            {
                if (string.Equals(locate.Source, "GUARDA", StringComparison.OrdinalIgnoreCase))
                {
                    ErrorComando recuperacao = NFComProtocolRecovery.RecoverFromGuardaAndCopyToXmls(cnpj, locate.FilePath, payload);
                    if (!recuperacao.Success)
                    {
                        return recuperacao;
                    }

                    Console.WriteLine(recuperacao.Mensagem);
                }
            }

            if (string.IsNullOrWhiteSpace(payload.NumeroProtocolo)
                || !payload.StatusProtocolo.HasValue
                || payload.StatusProtocolo.Value != 100)
            {
                return ErrorComando.Fail("XML sem protocolo autorizado (cStat=100). Insercao em NFModelo62_Envio nao realizada.");
            }

            int? empresaId = _repo.GetEmpresaIdByCnpj(cnpj);
            if (!empresaId.HasValue)
            {
                return ErrorComando.Fail("EmpresaID nao encontrado para o CNPJ informado na tabela Empresas.");
            }

            int? notaFiscalId = _repo.GetNotaFiscalId(empresaId.Value, numeroNF, payload.Serie, payload.TipoAmbiente);
            if (!notaFiscalId.HasValue)
            {
                return ErrorComando.Fail("NotaFiscalID nao encontrado na NFModelo62 para EmpresaID/NumeroNF/Serie/TipoAmbiente.");
            }

            ErrorComando up = _repo.UpsertEnvio(notaFiscalId.Value, payload);
            if (!up.Success)
            {
                return ErrorComando.Fail("Falha ao atualizar/inserir NFModelo62_Envio: " + up.Mensagem);
            }

            return ErrorComando.Ok("NFModelo62_Envio sincronizada com sucesso (Fonte: " + locate.Source + ").", up.LinhasAfetadas);
        }

        public ErrorComando Preprocessar(string cnpj, IEnumerable<long> numerosNF)
        {
            if (numerosNF == null)
            {
                return ErrorComando.Fail("Lista de nNF nao informada.");
            }

            List<long> lista = numerosNF.Where(x => x > 0).Distinct().ToList();
            if (lista.Count == 0)
            {
                return ErrorComando.Fail("Lista de nNF vazia ou invalida.");
            }

            int ok = 0;
            int falha = 0;
            var falhas = new List<string>();

            foreach (long numeroNF in lista)
            {
                Console.WriteLine();
                Console.WriteLine(">>> Processando nNF: " + numeroNF);
                ErrorComando r = Processar(cnpj, numeroNF);

                if (r.Success)
                {
                    ok++;
                    Console.WriteLine("OK nNF " + numeroNF + ": " + r.Mensagem);
                }
                else
                {
                    falha++;
                    falhas.Add("nNF " + numeroNF + ": " + r.Mensagem);
                    Console.WriteLine("FALHA nNF " + numeroNF + ": " + r.Mensagem);
                }
            }

            if (falha > 0)
            {
                return ErrorComando.Fail("Processamento concluido com falhas. Sucesso: " + ok + ", Falha: " + falha + ". Detalhes: " + string.Join(" | ", falhas));
            }

            return ErrorComando.Ok("Processamento concluido com sucesso. Total nNF: " + ok + ".");
        }

        public ErrorComando PreprocessarAutomatico()
        {
            ErrorComando erroBusca;
            List<NotaPendenteEnvio> notas = _repo.ListarPendentesSemEnvio(out erroBusca);
            if (!erroBusca.Success)
            {
                return ErrorComando.Fail("Falha ao buscar pendencias no banco: " + erroBusca.Mensagem);
            }

            if (notas.Count == 0)
            {
                return ErrorComando.Fail("Nenhuma pendencia encontrada (NFModelo62.Enviada=1 sem registro em NFModelo62_Envio).");
            }

            int ok = 0;
            int falha = 0;
            var falhas = new List<string>();

            foreach (NotaPendenteEnvio nota in notas)
            {
                Console.WriteLine();
                Console.WriteLine(">>> Processando pendencia NotaFiscalID " + nota.NotaFiscalID + " | CNPJ " + nota.Cnpj + " | nNF " + nota.NumeroNF);
                ErrorComando r = Processar(nota.Cnpj, nota.NumeroNF);

                if (r.Success)
                {
                    ok++;
                    Console.WriteLine("OK CNPJ " + nota.Cnpj + " nNF " + nota.NumeroNF + ": " + r.Mensagem);
                }
                else
                {
                    falha++;
                    falhas.Add("CNPJ " + nota.Cnpj + " nNF " + nota.NumeroNF + ": " + r.Mensagem);
                    Console.WriteLine("FALHA CNPJ " + nota.Cnpj + " nNF " + nota.NumeroNF + ": " + r.Mensagem);
                }
            }

            if (falha > 0)
            {
                return ErrorComando.Fail("Processamento automatico concluido com falhas. Sucesso: " + ok + ", Falha: " + falha + ". Detalhes: " + string.Join(" | ", falhas));
            }

            return ErrorComando.Ok("Processamento automatico concluido com sucesso. Total processado: " + ok + ".");
        }
    }
}
