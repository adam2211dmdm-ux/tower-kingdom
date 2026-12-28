using System.Collections.Generic;
using System.Text;

// Arabic shaping + simple bidi for Unity legacy Text (Unity has no built-in Arabic shaping).
// Converts logical-order Arabic to presentation forms in visual order. Numbers/Latin runs stay LTR.
public static class ArabicShaper
{
    // base -> { isolated, final, initial, medial }
    static readonly Dictionary<int,int[]> Forms = new Dictionary<int,int[]> {
        { 0x0621, new int[]{0xFE80,0xFE80,0xFE80,0xFE80} },
        { 0x0622, new int[]{0xFE81,0xFE82,0xFE81,0xFE82} },
        { 0x0623, new int[]{0xFE83,0xFE84,0xFE83,0xFE84} },
        { 0x0624, new int[]{0xFE85,0xFE86,0xFE85,0xFE86} },
        { 0x0625, new int[]{0xFE87,0xFE88,0xFE87,0xFE88} },
        { 0x0626, new int[]{0xFE89,0xFE8A,0xFE8B,0xFE8C} },
        { 0x0627, new int[]{0xFE8D,0xFE8E,0xFE8D,0xFE8E} },
        { 0x0628, new int[]{0xFE8F,0xFE90,0xFE91,0xFE92} },
        { 0x0629, new int[]{0xFE93,0xFE94,0xFE93,0xFE94} },
        { 0x062A, new int[]{0xFE95,0xFE96,0xFE97,0xFE98} },
        { 0x062B, new int[]{0xFE99,0xFE9A,0xFE9B,0xFE9C} },
        { 0x062C, new int[]{0xFE9D,0xFE9E,0xFE9F,0xFEA0} },
        { 0x062D, new int[]{0xFEA1,0xFEA2,0xFEA3,0xFEA4} },
        { 0x062E, new int[]{0xFEA5,0xFEA6,0xFEA7,0xFEA8} },
        { 0x062F, new int[]{0xFEA9,0xFEAA,0xFEA9,0xFEAA} },
        { 0x0630, new int[]{0xFEAB,0xFEAC,0xFEAB,0xFEAC} },
        { 0x0631, new int[]{0xFEAD,0xFEAE,0xFEAD,0xFEAE} },
        { 0x0632, new int[]{0xFEAF,0xFEB0,0xFEAF,0xFEB0} },
        { 0x0633, new int[]{0xFEB1,0xFEB2,0xFEB3,0xFEB4} },
        { 0x0634, new int[]{0xFEB5,0xFEB6,0xFEB7,0xFEB8} },
        { 0x0635, new int[]{0xFEB9,0xFEBA,0xFEBB,0xFEBC} },
        { 0x0636, new int[]{0xFEBD,0xFEBE,0xFEBF,0xFEC0} },
        { 0x0637, new int[]{0xFEC1,0xFEC2,0xFEC3,0xFEC4} },
        { 0x0638, new int[]{0xFEC5,0xFEC6,0xFEC7,0xFEC8} },
        { 0x0639, new int[]{0xFEC9,0xFECA,0xFECB,0xFECC} },
        { 0x063A, new int[]{0xFECD,0xFECE,0xFECF,0xFED0} },
        { 0x0641, new int[]{0xFED1,0xFED2,0xFED3,0xFED4} },
        { 0x0642, new int[]{0xFED5,0xFED6,0xFED7,0xFED8} },
        { 0x0643, new int[]{0xFED9,0xFEDA,0xFEDB,0xFEDC} },
        { 0x0644, new int[]{0xFEDD,0xFEDE,0xFEDF,0xFEE0} },
        { 0x0645, new int[]{0xFEE1,0xFEE2,0xFEE3,0xFEE4} },
        { 0x0646, new int[]{0xFEE5,0xFEE6,0xFEE7,0xFEE8} },
        { 0x0647, new int[]{0xFEE9,0xFEEA,0xFEEB,0xFEEC} },
        { 0x0648, new int[]{0xFEED,0xFEEE,0xFEED,0xFEEE} },
        { 0x0649, new int[]{0xFEEF,0xFEF0,0xFBE8,0xFBE9} },
        { 0x064A, new int[]{0xFEF1,0xFEF2,0xFEF3,0xFEF4} },
    };
    static bool IsArabic(char c){ return Forms.ContainsKey(c); }
    static bool JoinsPrev(char c){ return IsArabic(c) && Forms[c][1]!=Forms[c][0]; } // has final form
    static bool JoinsNext(char c){ return IsArabic(c) && Forms[c][2]!=Forms[c][0]; } // has initial form

    static bool IsLtr(char c){ return char.IsLetterOrDigit(c) && !IsArabic(c); }
    public static string Shape(string s)
    {
        if (string.IsNullOrEmpty(s)) return s;
        bool anyAr=false; foreach(var c in s) if(IsArabic(c)) anyAr=true;
        if(!anyAr) return s;
        // tokenize into Arabic / LTR / neutral runs (per line)
        var lines=s.Split('\n'); var outLines=new List<string>();
        foreach(var line in lines){
            var runs=new List<string>(); var kinds=new List<int>(); //0 ar 1 ltr 2 neutral
            int i=0;
            while(i<line.Length){
                int k=IsArabic(line[i])?0:IsLtr(line[i])?1:2;
                int j=i;
                while(j<line.Length){
                    int kk=IsArabic(line[j])?0:IsLtr(line[j])?1:2;
                    // digits with . , / % stay one LTR run; spaces join arabic run
                    if(kk!=k){
                        if(k==0 && line[j]==' ' && j+1<line.Length && IsArabic(line[j+1])){ j++; continue; }
                        if(k==1 && (line[j]=='.'||line[j]==','||line[j]=='/'||line[j]=='%') && j+1<line.Length && char.IsDigit(line[j+1])){ j++; continue; }
                        break;
                    }
                    j++;
                }
                runs.Add(line.Substring(i,j-i)); kinds.Add(k); i=j;
            }
            // RTL base: visual order = reverse run order; neutrals between same-kind keep place via reversal
            var sb=new StringBuilder();
            for(int r=runs.Count-1;r>=0;r--){
                if(kinds[r]==0) sb.Append(ShapeRun(runs[r]));
                else if(kinds[r]==1) sb.Append(runs[r]);
                else {
                    // mirror brackets in RTL context
                    foreach(var c in runs[r]) sb.Append(c=='('?')':c==')'?'(':c);
                }
            }
            outLines.Add(sb.ToString());
        }
        return string.Join("\n",outLines);
    }
    static string ShapeRun(string s)
    {
        var shaped = new char[s.Length];
        for(int i=0;i<s.Length;i++){
            char c=s[i];
            if(!IsArabic(c)){ shaped[i]=c; continue; }
            bool prev = i>0 && JoinsNext(s[i-1]);
            bool next = i<s.Length-1 && JoinsPrev(s[i+1]);
            int idx = prev&&next?3 : prev?1 : next?2 : 0;
            shaped[i]=(char)Forms[c][idx];
        }
        // visual order = reverse, but keep digit sequences intact (none inside arabic runs here)
        var sb=new StringBuilder();
        for(int i=shaped.Length-1;i>=0;i--) sb.Append(shaped[i]);
        return sb.ToString();
    }
}
