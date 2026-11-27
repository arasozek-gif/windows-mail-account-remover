using System;
using System.Collections;
using System.Collections.Generic;
using System.Globalization;
using System.Text;

namespace GmailTemizle
{
    /// <summary>Sayının dosyadaki ham yazımı; yeniden yazılırken aynen korunur (yuvarlanmaz).</summary>
    public sealed class JsonSayi
    {
        public readonly string Ham;
        public JsonSayi(string ham) { Ham = ham; }
        public override string ToString() { return Ham; }
        public override bool Equals(object o) { var s = o as JsonSayi; return s != null && s.Ham == Ham; }
        public override int GetHashCode() { return Ham.GetHashCode(); }
    }

    /// <summary>Anahtar sırasını koruyan JSON nesnesi.</summary>
    public sealed class JsonNesne
    {
        public readonly List<KeyValuePair<string, object>> Uyeler = new List<KeyValuePair<string, object>>();

        public int Sayi { get { return Uyeler.Count; } }

        int Sira(string anahtar)
        {
            for (int i = 0; i < Uyeler.Count; i++) if (Uyeler[i].Key == anahtar) return i;
            return -1;
        }

        public bool Var(string anahtar) { return Sira(anahtar) >= 0; }

        public object Al(string anahtar)
        {
            int i = Sira(anahtar);
            return i < 0 ? null : Uyeler[i].Value;
        }

        public void Ata(string anahtar, object deger)
        {
            int i = Sira(anahtar);
            var kv = new KeyValuePair<string, object>(anahtar, deger);
            if (i < 0) Uyeler.Add(kv); else Uyeler[i] = kv;
        }

        public bool Kaldir(string anahtar)
        {
            int i = Sira(anahtar);
            if (i < 0) return false;
            Uyeler.RemoveAt(i);
            return true;
        }

        public List<string> Anahtarlar()
        {
            var l = new List<string>();
            foreach (var kv in Uyeler) l.Add(kv.Key);
            return l;
        }
    }

    /// <summary>
    /// Küçük JSON okuyucu/yazıcı. Tarayıcı dosyalarını (Local State, logins.json) yeniden yazarken yalnız istenen
    /// kaydı çıkarmak için: sayılar ham metin, anahtarlar sırasıyla korunur; başka hiçbir değer değişmez.
    /// Nesne JsonNesne, dizi List&lt;object&gt;, metin string, true/false bool, null null, sayı JsonSayi.
    /// </summary>
    public static class Json
    {
        public static object Oku(string metin)
        {
            int i = metin.Length > 0 && metin[0] == '﻿' ? 1 : 0;
            object v = Deger(metin, ref i);
            Bosluk(metin, ref i);
            if (i != metin.Length) throw Hata(i, "fazladan karakter");
            return v;
        }

        static FormatException Hata(int i, string ne) { return new FormatException("JSON okunamadı (" + ne + ", konum " + i + ")"); }

        static void Bosluk(string m, ref int i)
        {
            while (i < m.Length && (m[i] == ' ' || m[i] == '\t' || m[i] == '\r' || m[i] == '\n')) i++;
        }

        static bool Gelen(string m, int i, string s) { return i + s.Length <= m.Length && string.CompareOrdinal(m, i, s, 0, s.Length) == 0; }

        static object Deger(string m, ref int i)
        {
            Bosluk(m, ref i);
            if (i >= m.Length) throw Hata(i, "beklenmeyen son");
            char c = m[i];
            if (c == '{') return Nesne(m, ref i);
            if (c == '[') return Dizi(m, ref i);
            if (c == '"') return Metin(m, ref i);
            if (Gelen(m, i, "true")) { i += 4; return true; }
            if (Gelen(m, i, "false")) { i += 5; return false; }
            if (Gelen(m, i, "null")) { i += 4; return null; }
            if (c == '-' || (c >= '0' && c <= '9')) return Sayi(m, ref i);
            throw Hata(i, "beklenmeyen karakter");
        }

        static JsonNesne Nesne(string m, ref int i)
        {
            var n = new JsonNesne();
            i++;
            Bosluk(m, ref i);
            if (i < m.Length && m[i] == '}') { i++; return n; }
            while (true)
            {
                Bosluk(m, ref i);
                if (i >= m.Length || m[i] != '"') throw Hata(i, "anahtar bekleniyordu");
                string a = Metin(m, ref i);
                Bosluk(m, ref i);
                if (i >= m.Length || m[i] != ':') throw Hata(i, "':' bekleniyordu");
                i++;
                n.Uyeler.Add(new KeyValuePair<string, object>(a, Deger(m, ref i)));
                Bosluk(m, ref i);
                if (i < m.Length && m[i] == ',') { i++; continue; }
                if (i < m.Length && m[i] == '}') { i++; return n; }
                throw Hata(i, "',' ya da '}' bekleniyordu");
            }
        }

        static List<object> Dizi(string m, ref int i)
        {
            var d = new List<object>();
            i++;
            Bosluk(m, ref i);
            if (i < m.Length && m[i] == ']') { i++; return d; }
            while (true)
            {
                d.Add(Deger(m, ref i));
                Bosluk(m, ref i);
                if (i < m.Length && m[i] == ',') { i++; continue; }
                if (i < m.Length && m[i] == ']') { i++; return d; }
                throw Hata(i, "',' ya da ']' bekleniyordu");
            }
        }

        static string Metin(string m, ref int i)
        {
            var sb = new StringBuilder();
            i++;
            while (i < m.Length)
            {
                char c = m[i++];
                if (c == '"') return sb.ToString();
                if (c != '\\') { sb.Append(c); continue; }
                if (i >= m.Length) break;
                char e = m[i++];
                switch (e)
                {
                    case '"': sb.Append('"'); break;
                    case '\\': sb.Append('\\'); break;
                    case '/': sb.Append('/'); break;
                    case 'b': sb.Append('\b'); break;
                    case 'f': sb.Append('\f'); break;
                    case 'n': sb.Append('\n'); break;
                    case 'r': sb.Append('\r'); break;
                    case 't': sb.Append('\t'); break;
                    case 'u':
                        if (i + 4 > m.Length) throw Hata(i, "eksik \\u");
                        sb.Append((char)int.Parse(m.Substring(i, 4), NumberStyles.HexNumber, CultureInfo.InvariantCulture));
                        i += 4;
                        break;
                    default: throw Hata(i, "geçersiz kaçış");
                }
            }
            throw Hata(i, "kapanmamış metin");
        }

        static JsonSayi Sayi(string m, ref int i)
        {
            int bas = i;
            if (m[i] == '-') i++;
            while (i < m.Length && ((m[i] >= '0' && m[i] <= '9') || m[i] == '.' || m[i] == 'e' || m[i] == 'E' || m[i] == '+' || m[i] == '-')) i++;
            if (i == bas || (i == bas + 1 && m[bas] == '-')) throw Hata(bas, "sayı");
            return new JsonSayi(m.Substring(bas, i - bas));
        }

        // ---------------- Yazma ----------------

        public static string Yaz(object deger)
        {
            var sb = new StringBuilder();
            Yaz(sb, deger);
            return sb.ToString();
        }

        static void Yaz(StringBuilder sb, object v)
        {
            if (v == null) { sb.Append("null"); return; }
            var s = v as string;
            if (s != null) { MetinYaz(sb, s); return; }
            if (v is bool) { sb.Append((bool)v ? "true" : "false"); return; }
            var sayi = v as JsonSayi;
            if (sayi != null) { sb.Append(sayi.Ham); return; }
            var n = v as JsonNesne;
            if (n != null)
            {
                sb.Append('{');
                for (int k = 0; k < n.Uyeler.Count; k++)
                {
                    if (k > 0) sb.Append(',');
                    MetinYaz(sb, n.Uyeler[k].Key);
                    sb.Append(':');
                    Yaz(sb, n.Uyeler[k].Value);
                }
                sb.Append('}');
                return;
            }
            var d = v as IList;
            if (d != null)
            {
                sb.Append('[');
                for (int k = 0; k < d.Count; k++) { if (k > 0) sb.Append(','); Yaz(sb, d[k]); }
                sb.Append(']');
                return;
            }
            if (v is int || v is long) { sb.Append(Convert.ToString(v, CultureInfo.InvariantCulture)); return; }
            throw new ArgumentException("JSON'a yazılamayan tür: " + v.GetType().Name);
        }

        static void MetinYaz(StringBuilder sb, string s)
        {
            sb.Append('"');
            for (int k = 0; k < s.Length; k++)
            {
                char c = s[k];
                switch (c)
                {
                    case '"': sb.Append("\\\""); break;
                    case '\\': sb.Append("\\\\"); break;
                    case '\n': sb.Append("\\n"); break;
                    case '\r': sb.Append("\\r"); break;
                    case '\t': sb.Append("\\t"); break;
                    case '\b': sb.Append("\\b"); break;
                    case '\f': sb.Append("\\f"); break;
                    default:
                        if (char.IsHighSurrogate(c) && k + 1 < s.Length && char.IsLowSurrogate(s[k + 1])) { sb.Append(c).Append(s[++k]); }
                        else if (c < 0x20 || char.IsSurrogate(c) || c == (char)0x2028 || c == (char)0x2029) sb.Append("\\u").Append(((int)c).ToString("x4"));
                        else sb.Append(c);
                        break;
                }
            }
            sb.Append('"');
        }
    }
}
