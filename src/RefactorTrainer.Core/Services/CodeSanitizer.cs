using System.Text.RegularExpressions;
using System.Text;

namespace RefactorTrainer.Core.Services;

/// <summary>
/// 룰 정규식 매칭 전에 코드에서 주석을 제거한다.
/// 문자열/문자 리터럴은 인식해 그 안의 '//', '/*' 를 주석으로 오인하지 않는다
/// (예: "http://..." 가 깨지지 않음). 리터럴 내용 자체는 보존한다.
/// </summary>
public static class CodeSanitizer
{
    public static string RemoveComments(string code)
    {
        if (string.IsNullOrEmpty(code)) return code ?? "";

        var sb = new StringBuilder(code.Length);
        int i = 0, n = code.Length;

        while (i < n)
        {
            char c = code[i];
            char next = i + 1 < n ? code[i + 1] : '\0';

            // 줄 주석
            if (c == '/' && next == '/')
            {
                while (i < n && code[i] != '\n') i++;
                continue;
            }

            // 블록 주석
            if (c == '/' && next == '*')
            {
                i += 2;
                while (i < n && !(code[i] == '*' && i + 1 < n && code[i + 1] == '/')) i++;
                i += 2; // '*/' 소비 (끝까지 닫히지 않아도 안전)
                sb.Append(' ');
                continue;
            }

            // 축자(verbatim) 문자열: @"..."  ("" 는 이스케이프된 따옴표)
            if (c == '@' && next == '"')
            {
                sb.Append(c).Append(next);
                i += 2;
                while (i < n)
                {
                    if (code[i] == '"')
                    {
                        if (i + 1 < n && code[i + 1] == '"') { sb.Append('"').Append('"'); i += 2; continue; }
                        sb.Append('"'); i++; break;
                    }
                    sb.Append(code[i]); i++;
                }
                continue;
            }

            // 일반 문자열: "..." (역슬래시 이스케이프)
            if (c == '"')
            {
                sb.Append(c); i++;
                while (i < n)
                {
                    char s = code[i];
                    if (s == '\\' && i + 1 < n) { sb.Append(s).Append(code[i + 1]); i += 2; continue; }
                    sb.Append(s); i++;
                    if (s == '"') break;
                }
                continue;
            }

            // 문자 리터럴: '...'
            if (c == '\'')
            {
                sb.Append(c); i++;
                while (i < n)
                {
                    char s = code[i];
                    if (s == '\\' && i + 1 < n) { sb.Append(s).Append(code[i + 1]); i += 2; continue; }
                    sb.Append(s); i++;
                    if (s == '\'') break;
                }
                continue;
            }

            sb.Append(c);
            i++;
        }

        return sb.ToString();
    }

    /// <summary>공백을 하나로 모아 비교용 문자열로 만든다.</summary>
    public static string Normalize(string s) =>
        Regex.Replace(s ?? "", @"\s+", " ").Trim();
}
