using System.Collections.Generic;
using System.Globalization;
using System.Text;
using UnityEngine;

namespace KFood.Data
{
    /// <summary>CSV 한 행. 컬럼 이름으로 값을 읽는다.</summary>
    public class CsvRow
    {
        readonly Dictionary<string, int> header;
        readonly string[] cells;
        readonly string source;
        public readonly int Line;

        public CsvRow(Dictionary<string, int> header, string[] cells, string source, int line)
        {
            this.header = header;
            this.cells = cells;
            this.source = source;
            Line = line;
        }

        public string Str(string col, string def = "")
        {
            if (!header.TryGetValue(col, out int i))
            {
                Debug.LogWarning($"[CSV] {source}: 컬럼 '{col}' 이(가) 없음");
                return def;
            }
            if (i >= cells.Length) return def;
            return cells[i].Trim();
        }

        public int Int(string col, int def = 0)
        {
            string s = Str(col);
            if (s.Length == 0) return def;
            if (int.TryParse(s, NumberStyles.Integer, CultureInfo.InvariantCulture, out int v)) return v;
            Debug.LogWarning($"[CSV] {source} {Line}행 '{col}' 정수 변환 실패: '{s}'");
            return def;
        }

        public float Float(string col, float def = 0f)
        {
            string s = Str(col);
            if (s.Length == 0) return def;
            if (float.TryParse(s, NumberStyles.Float, CultureInfo.InvariantCulture, out float v)) return v;
            Debug.LogWarning($"[CSV] {source} {Line}행 '{col}' 실수 변환 실패: '{s}'");
            return def;
        }

        public bool Bool(string col, bool def = false)
        {
            string s = Str(col).ToLowerInvariant();
            if (s.Length == 0) return def;
            return s == "true" || s == "1" || s == "y" || s == "yes";
        }
    }

    /// <summary>Resources 폴더의 CSV를 읽어 행 목록으로 돌려준다. 첫 줄은 헤더, '#'으로 시작하는 줄은 주석.</summary>
    public static class CsvTable
    {
        public static List<CsvRow> Load(string resourcePath)
        {
            var asset = Resources.Load<TextAsset>(resourcePath);
            if (asset == null)
            {
                Debug.LogError($"[CSV] Resources/{resourcePath}.csv 를 찾을 수 없음");
                return new List<CsvRow>();
            }
            return Parse(asset.text, resourcePath);
        }

        public static List<CsvRow> Parse(string text, string source)
        {
            var rows = new List<CsvRow>();
            if (string.IsNullOrEmpty(text)) return rows;
            if (text[0] == '﻿') text = text.Substring(1); // 엑셀 BOM 제거

            string[] lines = text.Split('\n');
            Dictionary<string, int> header = null;

            for (int n = 0; n < lines.Length; n++)
            {
                string line = lines[n].TrimEnd('\r');
                if (line.Trim().Length == 0 || line.TrimStart().StartsWith("#")) continue;

                string[] cells = SplitLine(line);
                if (header == null)
                {
                    header = new Dictionary<string, int>();
                    for (int i = 0; i < cells.Length; i++) header[cells[i].Trim()] = i;
                    continue;
                }
                rows.Add(new CsvRow(header, cells, source, n + 1));
            }
            return rows;
        }

        static string[] SplitLine(string line)
        {
            var result = new List<string>();
            var sb = new StringBuilder();
            bool inQuote = false;

            for (int i = 0; i < line.Length; i++)
            {
                char c = line[i];
                if (inQuote)
                {
                    if (c == '"')
                    {
                        if (i + 1 < line.Length && line[i + 1] == '"') { sb.Append('"'); i++; }
                        else inQuote = false;
                    }
                    else sb.Append(c);
                }
                else
                {
                    if (c == '"') inQuote = true;
                    else if (c == ',') { result.Add(sb.ToString()); sb.Length = 0; }
                    else sb.Append(c);
                }
            }
            result.Add(sb.ToString());
            return result.ToArray();
        }
    }
}
