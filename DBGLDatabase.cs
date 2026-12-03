
using System;
using System.Collections.Generic;
using System.Globalization;
using System.IO;
using System.Text;

namespace DBGLLibrary
{
    public class DBGLGame
    {
        public int Id { get; set; }
        public string Title { get; set; }
        public string ConfigFile { get; set; }
    }

    public static class DBGLDatabase
    {
        public static List<DBGLGame> Read(string databaseFile)
        {
            var games = new List<DBGLGame>();

            foreach (string line in File.ReadLines(databaseFile))
            {
                string trimmed = line.Trim();

                if (!trimmed.StartsWith(
                    "INSERT INTO GAMES VALUES(",
                    StringComparison.OrdinalIgnoreCase))
                {
                    continue;
                }

                int start = trimmed.IndexOf('(');
                int end = trimmed.LastIndexOf(')');

                if (start < 0 || end <= start)
                    continue;

                List<string> values = ParseValues(
                    trimmed.Substring(start + 1, end - start - 1));

                // GAMES.CONFFILE is column 15.
                if (values.Count <= 15)
                    continue;

                int id;

                if (!int.TryParse(
                    values[0],
                    NumberStyles.Integer,
                    CultureInfo.InvariantCulture,
                    out id))
                {
                    continue;
                }

                string title = values[1];
                string configFile = values[15];

                if (string.IsNullOrWhiteSpace(title) ||
                    string.IsNullOrWhiteSpace(configFile))
                {
                    continue;
                }

                games.Add(new DBGLGame
                {
                    Id = id,
                    Title = title,
                    ConfigFile = configFile
                });
            }

            return games;
        }

        private static List<string> ParseValues(string input)
        {
            var result = new List<string>();
            var current = new StringBuilder();

            bool quoted = false;

            for (int i = 0; i < input.Length; i++)
            {
                char c = input[i];

                if (quoted)
                {
                    if (c == '\'')
                    {
                        if (i + 1 < input.Length &&
                            input[i + 1] == '\'')
                        {
                            current.Append('\'');
                            i++;
                        }
                        else
                        {
                            quoted = false;
                        }
                    }
                    else
                    {
                        current.Append(c);
                    }
                }
                else
                {
                    if (c == '\'')
                    {
                        quoted = true;
                    }
                    else if (c == ',')
                    {
                        result.Add(Decode(current.ToString().Trim()));
                        current.Clear();
                    }
                    else
                    {
                        current.Append(c);
                    }
                }
            }

            result.Add(Decode(current.ToString().Trim()));

            return result;
        }

        private static string Decode(string value)
        {
            if (string.Equals(
                value, "NULL",
                StringComparison.OrdinalIgnoreCase))
            {
                return null;
            }

            var result = new StringBuilder();

            for (int i = 0; i < value.Length; i++)
            {
                if (value[i] != '\\' || i + 1 >= value.Length)
                {
                    result.Append(value[i]);
                    continue;
                }

                char next = value[++i];

                switch (next)
                {
                    case 'u':
                        if (i + 4 < value.Length)
                        {
                            string hex = value.Substring(i + 1, 4);
                            ushort code;

                            if (ushort.TryParse(
                                hex,
                                NumberStyles.HexNumber,
                                CultureInfo.InvariantCulture,
                                out code))
                            {
                                result.Append((char)code);
                                i += 4;
                            }
                            else
                            {
                                result.Append("\\u");
                            }
                        }
                        else
                        {
                            result.Append("\\u");
                        }
                        break;

                    case 'n': result.Append('\n'); break;
                    case 'r': result.Append('\r'); break;
                    case 't': result.Append('\t'); break;
                    case 'b': result.Append('\b'); break;
                    case 'f': result.Append('\f'); break;
                    case '\\': result.Append('\\'); break;

                    default:
                        result.Append('\\');
                        result.Append(next);
                        break;
                }
            }

            return result.ToString();
        }
    }
}
