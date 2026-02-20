using System;
using System.Data;
using System.Data.SqlClient;

namespace ReprocessaNFCom62
{
    public sealed class Connection : IDisposable
    {
        private readonly SqlConnection _conn;
        private SqlTransaction _transacao;

        public SqlCommand ComandoSQL { get; private set; }

        public Connection(string connectionString)
        {
            _conn = new SqlConnection(connectionString);
            ComandoSQL = new SqlCommand
            {
                Connection = _conn,
                CommandTimeout = 180
            };
        }

        public bool AbreConexao(bool transacao)
        {
            try
            {
                if (_conn.State == ConnectionState.Closed)
                {
                    _conn.Open();
                    if (transacao)
                    {
                        _transacao = _conn.BeginTransaction();
                        ComandoSQL.Transaction = _transacao;
                    }
                }

                return true;
            }
            catch
            {
                return false;
            }
        }

        public bool FechaConexao()
        {
            try
            {
                if (_conn.State == ConnectionState.Open)
                {
                    _conn.Close();
                }

                return true;
            }
            catch
            {
                return false;
            }
        }

        public void FinalizaTransacao(bool commit)
        {
            if (_transacao == null)
            {
                return;
            }

            if (commit)
            {
                _transacao.Commit();
            }
            else
            {
                _transacao.Rollback();
            }

            FechaConexao();
        }

        public ErrorComando ExecutaComando(bool transacao)
        {
            var retorno = new ErrorComando();
            SetParameterDBNull();

            if (!AbreConexao(transacao))
            {
                return ErrorComando.Fail("Nao foi possivel abrir conexao.");
            }

            try
            {
                retorno.LinhasAfetadas = ComandoSQL.ExecuteNonQuery();
                retorno.Success = retorno.LinhasAfetadas >= 0;
                retorno.Mensagem = retorno.Success ? "OK" : "Nenhuma linha afetada";
            }
            catch (Exception e)
            {
                retorno.LinhasAfetadas = -1;
                retorno.Success = false;
                retorno.Mensagem = e.Message;
            }
            finally
            {
                ComandoSQL.Parameters.Clear();
                if (!transacao)
                {
                    FechaConexao();
                }
            }

            return retorno;
        }

        public DataTable ExecutaSelect(ref ErrorComando retorno)
        {
            SetParameterDBNull();

            if (!AbreConexao(false))
            {
                retorno.Success = false;
                retorno.Mensagem = "Nao foi possivel abrir conexao.";
                retorno.LinhasAfetadas = -1;
                return null;
            }

            var dt = new DataTable();
            try
            {
                dt.Load(ComandoSQL.ExecuteReader());
                retorno.Success = true;
                retorno.LinhasAfetadas = dt.Rows.Count;
            }
            catch (Exception ex)
            {
                retorno.Success = false;
                retorno.Mensagem = ex.Message;
                retorno.LinhasAfetadas = -1;
                dt = null;
            }
            finally
            {
                ComandoSQL.Parameters.Clear();
                FechaConexao();
            }

            return dt;
        }

        private void SetParameterDBNull()
        {
            if (ComandoSQL.Parameters == null || ComandoSQL.Parameters.Count == 0)
            {
                return;
            }

            foreach (SqlParameter parameter in ComandoSQL.Parameters)
            {
                if (parameter.Value == null)
                {
                    parameter.Value = DBNull.Value;
                }
            }
        }

        public void Dispose()
        {
            try
            {
                ComandoSQL?.Dispose();
            }
            catch
            {
            }

            try
            {
                if (_conn != null)
                {
                    if (_conn.State == ConnectionState.Open)
                    {
                        _conn.Close();
                    }

                    _conn.Dispose();
                }
            }
            catch
            {
            }
        }
    }
}
