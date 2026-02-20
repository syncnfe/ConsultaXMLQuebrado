using System;
using System.Data;
using System.Data.SqlClient;

namespace ReprocessaNFCom62
{
    internal sealed class NFModelo62Repository
    {
        private readonly string _connectionString;

        public NFModelo62Repository(string connectionString)
        {
            _connectionString = connectionString;
        }

        public int? GetEmpresaIdByCnpj(string cnpj)
        {
            cnpj = StringUtils.OnlyDigits(cnpj);

            using (var c = new Connection(_connectionString))
            {
                var err = new ErrorComando();

                c.ComandoSQL.CommandText = @"
DECLARE @sql NVARCHAR(MAX) = NULL;
IF COL_LENGTH('Empresas','CNPJ') IS NOT NULL
    SET @sql = N'SELECT TOP 1 EmpresaID FROM Empresas WHERE REPLACE(REPLACE(REPLACE(CNPJ,''.'',''''),''/'',''''),''-'','''') = @CNPJ';
ELSE IF COL_LENGTH('Empresas','CNPJCPF') IS NOT NULL
    SET @sql = N'SELECT TOP 1 EmpresaID FROM Empresas WHERE REPLACE(REPLACE(REPLACE(CNPJCPF,''.'',''''),''/'',''''),''-'','''') = @CNPJ';
ELSE IF COL_LENGTH('Empresas','Cnpj') IS NOT NULL
    SET @sql = N'SELECT TOP 1 EmpresaID FROM Empresas WHERE REPLACE(REPLACE(REPLACE(Cnpj,''.'',''''),''/'',''''),''-'','''') = @CNPJ';
ELSE IF COL_LENGTH('Empresas','CnpjCpf') IS NOT NULL
    SET @sql = N'SELECT TOP 1 EmpresaID FROM Empresas WHERE REPLACE(REPLACE(REPLACE(CnpjCpf,''.'',''''),''/'',''''),''-'','''') = @CNPJ';

IF @sql IS NULL
BEGIN
    SELECT CAST(NULL AS INT) AS EmpresaID;
END
ELSE
BEGIN
    EXEC sp_executesql @sql, N'@CNPJ VARCHAR(20)', @CNPJ=@CNPJ;
END
";

                c.ComandoSQL.Parameters.Add("@CNPJ", SqlDbType.VarChar, 20).Value = cnpj;

                DataTable dt = c.ExecutaSelect(ref err);
                if (!err.Success || dt == null || dt.Rows.Count == 0)
                {
                    return null;
                }

                if (dt.Rows[0][0] == DBNull.Value)
                {
                    return null;
                }

                return Convert.ToInt32(dt.Rows[0][0]);
            }
        }

        public int? GetNotaFiscalId(int empresaId, long numeroNF, int serie, int tipoAmbiente)
        {
            using (var c = new Connection(_connectionString))
            {
                var err = new ErrorComando();

                c.ComandoSQL.CommandText = @"
SELECT TOP 1 NotaFiscalID
FROM NFModelo62 WITH (NOLOCK)
WHERE EmpresaID = @EmpresaID
  AND NumeroNF = @NumeroNF
  AND Serie = @Serie
  AND TipoAmbiente = @TipoAmbiente
  AND Modelo = 62
ORDER BY NotaFiscalID DESC
";

                c.ComandoSQL.Parameters.Add("@EmpresaID", SqlDbType.Int).Value = empresaId;
                c.ComandoSQL.Parameters.Add("@NumeroNF", SqlDbType.BigInt).Value = numeroNF;
                c.ComandoSQL.Parameters.Add("@Serie", SqlDbType.Int).Value = serie;
                c.ComandoSQL.Parameters.Add("@TipoAmbiente", SqlDbType.Int).Value = tipoAmbiente;

                DataTable dt = c.ExecutaSelect(ref err);
                if (!err.Success || dt == null || dt.Rows.Count == 0)
                {
                    return null;
                }

                return Convert.ToInt32(dt.Rows[0]["NotaFiscalID"]);
            }
        }

        public ErrorComando UpsertEnvio(int notaFiscalId, NFComXmlPayload payload)
        {
            using (var c = new Connection(_connectionString))
            {
                c.ComandoSQL.CommandText = @"
IF EXISTS (SELECT 1 FROM NFModelo62_Envio WITH (UPDLOCK, HOLDLOCK) WHERE NotaFiscalID = @NotaFiscalID)
BEGIN
    UPDATE NFModelo62_Envio
       SET Chave = @Chave,
           NumeroProtocolo = @NumeroProtocolo,
           StatusProtocolo = @StatusProtocolo,
           MotivoProtocolo = @MotivoProtocolo,
           DataAprovacao = @DataAprovacao,
           Aprovada = @Aprovada,
           ProtocoloAprovacao = @ProtocoloAprovacao,
           QRCodeURLNota = @QRCodeURLNota,
           Versao = @Versao
     WHERE NotaFiscalID = @NotaFiscalID;
END
ELSE
BEGIN
    INSERT INTO NFModelo62_Envio
    (
        NotaFiscalID,
        Chave,
        NumeroProtocolo,
        StatusProtocolo,
        MotivoProtocolo,
        DataAprovacao,
        Aprovada,
        ProtocoloAprovacao,
        QRCodeURLNota,
        Versao,
        DataEnvio
    )
    VALUES
    (
        @NotaFiscalID,
        @Chave,
        @NumeroProtocolo,
        @StatusProtocolo,
        @MotivoProtocolo,
        @DataAprovacao,
        @Aprovada,
        @ProtocoloAprovacao,
        @QRCodeURLNota,
        @Versao,
        GETDATE()
    );
END
";

                c.ComandoSQL.Parameters.Add("@NotaFiscalID", SqlDbType.Int).Value = notaFiscalId;
                c.ComandoSQL.Parameters.Add("@Chave", SqlDbType.VarChar, 60).Value = (object)payload.Chave ?? DBNull.Value;
                c.ComandoSQL.Parameters.Add("@NumeroProtocolo", SqlDbType.VarChar, 60).Value = (object)payload.NumeroProtocolo ?? DBNull.Value;
                c.ComandoSQL.Parameters.Add("@StatusProtocolo", SqlDbType.Int).Value = (object)payload.StatusProtocolo ?? DBNull.Value;
                c.ComandoSQL.Parameters.Add("@MotivoProtocolo", SqlDbType.VarChar, 500).Value = (object)payload.MotivoProtocolo ?? DBNull.Value;
                c.ComandoSQL.Parameters.Add("@DataAprovacao", SqlDbType.DateTime).Value = (object)payload.DataAprovacao ?? DBNull.Value;
                c.ComandoSQL.Parameters.Add("@Aprovada", SqlDbType.Bit).Value = payload.Aprovada;
                c.ComandoSQL.Parameters.Add("@ProtocoloAprovacao", SqlDbType.VarChar, 60).Value = (object)payload.NumeroProtocolo ?? DBNull.Value;
                c.ComandoSQL.Parameters.Add("@QRCodeURLNota", SqlDbType.VarChar, 500).Value = (object)payload.QrCodeUrl ?? DBNull.Value;
                c.ComandoSQL.Parameters.Add("@Versao", SqlDbType.VarChar, 50).Value = (object)payload.VersaoProc ?? DBNull.Value;

                return c.ExecutaComando(false);
            }
        }
    }
}
