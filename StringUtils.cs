using System.Linq;

namespace ReprocessaNFCom62
{
    internal static class StringUtils
    {
        public static string OnlyDigits(string value)
        {
            if (string.IsNullOrWhiteSpace(value))
            {
                return string.Empty;
            }

            char[] chars = value.Where(char.IsDigit).ToArray();
            return new string(chars);
        }
    }
}
