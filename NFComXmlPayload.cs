using System;

namespace ReprocessaNFCom62
{
    internal sealed class NFComXmlPayload
    {
        public string Chave { get; set; }
        public string NumeroProtocolo { get; set; }
        public int? StatusProtocolo { get; set; }
        public string MotivoProtocolo { get; set; }
        public DateTime? DataAprovacao { get; set; }
        public bool Aprovada { get; set; }
        public string QrCodeUrl { get; set; }
        public string VersaoProc { get; set; }
        public int TipoAmbiente { get; set; }
        public int Serie { get; set; }
        public long NumeroNF { get; set; }
    }
}
