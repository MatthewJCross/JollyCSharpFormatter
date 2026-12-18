using System.IO;
using System.Text;
using System.Text.RegularExpressions;
using System.Xml;

namespace JollyCSharpFormatter.Formatting
{
    internal static class XamlFormatter
    {
        private static readonly Regex Tokens = new Regex("<!--[\\s\\S]*?-->|<!\\[CDATA\\[[\\s\\S]*?\\]\\]>|<\\?[\\s\\S]*?\\?>|</?[A-Za-z_][^\\s<>/\"']*(?:[^<>\"']|\"[^\"]*\"|'[^']*')*>", RegexOptions.CultureInvariant);

        public static string Format(string source)
        {
            Validate(source);
            string result = Tokens.Replace(source, match => CollapseTag(match.Value));
            Validate(result);
            return result;
        }

        private static void Validate(string source)
        {
            using var reader = XmlReader.Create(new StringReader(source), new XmlReaderSettings
            {
                DtdProcessing = DtdProcessing.Prohibit,
                XmlResolver = null
            });

            while (reader.Read())
            {
            }
        }

        private static string CollapseTag(string tag)
        {
            if (tag.StartsWith("<!", StringComparison.Ordinal) || tag.StartsWith("<?", StringComparison.Ordinal))
            {
                return tag;
            }

            var result = new StringBuilder(tag.Length);
            char quote = '\0';
            bool space = false;

            foreach (char character in tag)
            {
                if (quote != '\0')
                {
                    result.Append(character);
                    if (character == quote)
                    {
                        quote = '\0';
                    }
                    continue;
                }

                if (character is ' ' or '\t' or '\r' or '\n')
                {
                    space = true;
                    continue;
                }

                if (space && character != '>')
                {
                    result.Append(' ');
                }
                space = false;

                if (character is '\'' or '"')
                {
                    quote = character;
                }
                result.Append(character);
            }

            return result.ToString();
        }
    }
}
