using Calcpad.OpenXml;
using System;
using System.Collections.Generic;
using System.Diagnostics;
using System.IO;
using System.Net;
using System.Text;
using System.Text.RegularExpressions;

namespace Calcpad.Cli
{
    internal partial class Converter
    {
        private readonly StringBuilder _sb = new();
        private readonly string _htmlWorksheet;
        private readonly bool _isSilent;

        internal Converter(bool isSilent)
        {
            var appUrl = $"file:///{Program.AppPath.Replace("\\", "/")}doc/";
            var templatePath =  $"{Program.AppPath}doc{Path.DirectorySeparatorChar}template{Program.AddCultureExt("html")}";
            _htmlWorksheet = File.ReadAllText(templatePath)
                .Replace("https://calcpad.local/", appUrl);
            _isSilent = isSilent;
        }

        internal void ToHtml(string html, string path)
        {
            File.WriteAllText(path, HtmlApplyWorksheet(html));
            if (!_isSilent && File.Exists(path))
                Run(path);
        }

        //  Plain-text / unicode output for code-only (terminal) workflows.
        //  Reuses the full HTML result (so all #directives, macros and the
        //  vector/matrix formatting are already applied) and converts it to
        //  readable unicode text. Writes the file and echoes to the console.
        internal void ToText(string html, string path)
        {
            var text = HtmlToText(html);
            if (!string.IsNullOrEmpty(path))
                File.WriteAllText(path, text);
            Console.OutputEncoding = Encoding.UTF8;
            Console.WriteLine(text);
        }

        internal static string HtmlToText(string html)
        {
            if (string.IsNullOrEmpty(html))
                return string.Empty;

            var s = html;
            //  Matrices: bottom-up — empty border cells, cells, rows, wrapper → [a b; c d]
            s = Regex.Replace(s, "<span class=\"td\"></span>", "");
            s = Regex.Replace(s, "<span class=\"td\">(.*?)</span>", "$1 ", RegexOptions.Singleline);
            s = Regex.Replace(s, "<span class=\"tr\">(.*?)</span>", "$1; ", RegexOptions.Singleline);
            s = Regex.Replace(s, "<span class=\"matrix\">(.*?)</span>", "[$1]", RegexOptions.Singleline);

            //  Superscript / subscript → unicode where possible, else ^x / _x
            s = Regex.Replace(s, "<sup>(.*?)</sup>", m => ToScript(m.Groups[1].Value, true), RegexOptions.Singleline);
            s = Regex.Replace(s, "<sub>(.*?)</sub>", m => ToScript(m.Groups[1].Value, false), RegexOptions.Singleline);

            //  Block elements → line breaks
            s = Regex.Replace(s, "<br\\s*/?>", "\n", RegexOptions.IgnoreCase);
            s = Regex.Replace(s, "</(p|h[1-6]|div|li|tr)>", "\n", RegexOptions.IgnoreCase);

            //  Strip every remaining tag, decode entities
            s = Regex.Replace(s, "<[^>]+>", "");
            s = WebUtility.HtmlDecode(s);

            //  Tidy matrix internals and whitespace
            s = s.Replace("; ]", "]").Replace(" ]", "]").Replace("[ ", "[");
            var lines = s.Split('\n');
            var sb = new StringBuilder();
            foreach (var line in lines)
            {
                var t = Regex.Replace(line, "[ \\t\\u00A0]+", " ").Trim();
                if (t.Length > 0)
                    sb.AppendLine(t);
            }
            return sb.ToString();
        }

        private const string Supers = "⁰¹²³⁴⁵⁶⁷⁸⁹⁺⁻⁼⁽⁾ⁿⁱ";
        private const string Subs = "₀₁₂₃₄₅₆₇₈₉₊₋₌₍₎ₙᵢ";
        private const string ScriptKeys = "0123456789+-=()ni";

        private static string ToScript(string content, bool super)
        {
            //  content may still contain tags (e.g. nested <var>) — strip first
            var inner = Regex.Replace(content, "<[^>]+>", "");
            inner = WebUtility.HtmlDecode(inner).Trim();
            var map = super ? Supers : Subs;
            var sb = new StringBuilder();
            foreach (var c in inner)
            {
                var k = ScriptKeys.IndexOf(c);
                if (k >= 0)
                    sb.Append(map[k]);
                else
                    return super ? "^" + inner : "_" + inner; //  fall back if any char is not mappable
            }
            return sb.ToString();
        }

        internal void ToOpenXml(string html, string path, List<string> expressions)
        {
            html = GetHtmlData(HtmlApplyWorksheet(html));
            new OpenXmlWriter(expressions).Convert(html, path);
            if (!_isSilent && File.Exists(path))
                Run(path);
        }
        internal void ToPdf(string html, string path)
        {
            var htmlFile = Path.ChangeExtension(path, ".html");
            File.WriteAllText(htmlFile, HtmlApplyWorksheet(html));
            
            string wkhtmltopdfPath;

            if (OperatingSystem.IsWindows())
            {
                wkhtmltopdfPath = Program.AppPath + "wkhtmltopdf.exe";
            }
            else
            {
                wkhtmltopdfPath = "/usr/bin/wkhtmltopdf";
                
                if (!File.Exists("/usr/bin/wkhtmltopdf"))
                {
                    throw new DirectoryNotFoundException("wkhtmltopdf not found.");
                }
            }
            
            var startInfo = new ProcessStartInfo
            {
                FileName = wkhtmltopdfPath
            };
            const string s = " --enable-local-file-access --disable-smart-shrinking --page-size A4  --margin-bottom 15 --margin-left 15 --margin-right 10 --margin-top 15 ";
            if (htmlFile.Contains(' ', StringComparison.Ordinal))
                startInfo.Arguments = s + '\"' + htmlFile + "\" \"" + path + '\"';
            else
                startInfo.Arguments = s + htmlFile + " " + path;

            startInfo.UseShellExecute = true;
            startInfo.WindowStyle = ProcessWindowStyle.Hidden;
            var process = Process.Start(startInfo);
            process?.WaitForExit();
            
            File.Delete(htmlFile);
            if (!_isSilent && File.Exists(path))
                Run(path);
        }

        private static void Run(string fileName) 
        {
            Process process = new()
            {
                StartInfo = new ProcessStartInfo(fileName)
                {
                    UseShellExecute = true
                }
            };
            process.Start();
        }

        private string HtmlApplyWorksheet(string s)
        {
            
            _sb.Append(_htmlWorksheet);
            _sb.Append(s);
            _sb.Append(" </body></html>");
            return _sb.ToString();
        }

        private static string GetHtmlData(string html)
        {
            var sb = new StringBuilder(500);
            const string header =
@"Version:1.0
StartHTML:0000000001
EndHTML:0000000002
StartFragment:0000000003
EndFragment:0000000004";
            const string startFragmentText = "<!DOCTYPE HTML><!--StartFragment-->";
            const string endFragmentText = "<!--EndFragment-->";
            var startHtml = header.Length;
            var startFragment = startHtml + startFragmentText.Length;
            var endFragment = startFragment + html.Length;
            var endHtml = endFragment + endFragmentText.Length;
            sb.Append(header);
            sb.Replace("0000000001", $"{startHtml,8}");
            sb.Replace("0000000002", $"{endHtml,8}");
            sb.Replace("0000000003", $"{startFragment,8}");
            sb.Replace("0000000004", $"{endFragment,8}");
            sb.Append(startFragmentText);
            sb.Append(html);
            sb.Append(endFragmentText);
            return sb.ToString();
        }
    }
}
