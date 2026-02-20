namespace ReprocessaNFCom62
{
    public class ErrorComando
    {
        public int LinhasAfetadas { get; set; }
        public bool Success { get; set; }
        public string Mensagem { get; set; }

        public static ErrorComando Ok(string msg, int linhas = 0)
        {
            return new ErrorComando
            {
                Success = true,
                Mensagem = msg,
                LinhasAfetadas = linhas
            };
        }

        public static ErrorComando Fail(string msg)
        {
            return new ErrorComando
            {
                Success = false,
                Mensagem = msg,
                LinhasAfetadas = -1
            };
        }
    }
}
