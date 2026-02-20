using System;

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
    }
}
