namespace ReprocessaNFCom62
{
    internal static class AppSettings
    {
        public const string GuardaBasePath = @"C:\Console Envio NFCom\guarda";
        public const string TempBasePath = @"C:\Console Envio NFCom\temp";
        public const string XmlsBasePath = @"C:\Console Envio NFCom\xmls";
        // Ajuste conforme seu ambiente.
        public const string DefaultConnectionString =
            @"Data Source=.\MSSQL2012;User ID=sa;Password=1;Initial Catalog=erp2015;";

        // Prefixos aceitos no nome do XML.
        public static readonly string[] XmlNamePatterns = { "NFcom_*.xml", "NFCom_*.xml", "NFe_*.xml" };

        // Posicao do nNF dentro da chave NFCom no nome do arquivo.
        // cUF(2) + AAMM(4) + CNPJ(14) + mod(2) + serie(3) + nNF(10) + tpEmis(1) + cNF(8) + cDV(1)
        public const int NFComKeyNnfStart = 2 + 4 + 14 + 2 + 3; // 25
        public const int NFComKeyNnfLength = 10;
    }
}
