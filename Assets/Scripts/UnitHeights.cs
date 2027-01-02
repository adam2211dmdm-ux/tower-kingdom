// UnitHeights.cs - Tower Kingdom
// One checked-in table of authored unit heights, read out of each FBX once by
// tools/unit_heights.py and never computed at runtime (main, 2027-01-02 02:12 EET).
//
// Three faults in one night had the same shape: the size bridge's drifting median, a skinned
// bounds read off unposed bones, and localBounds standing in for the authored body. Each one
// measured a body against something that was itself wrong, so each one found itself correct.
// This table is what those three compare against instead: a number in a diff, not a number
// derived from whatever happens to be standing on the field.
//
// A row that says UNREAD is not a zero. It means the generator could not read that file, or read
// a height no unit body has, and the caller is told so once rather than being handed a number.
using System.Collections.Generic;
using UnityEngine;

public static class UnitHeights
{
    const string Table = "unit-heights";   // Assets/Resources/unit-heights.txt
    static Dictionary<string, float> rows;
    static HashSet<string> unread;
    static readonly HashSet<string> reported = new HashSet<string>();

    static void Load()
    {
        if (rows != null) return;
        rows = new Dictionary<string, float>();
        unread = new HashSet<string>();
        var ta = Resources.Load<TextAsset>(Table);
        if (ta == null)
        {
            Debug.LogError("[TKHEIGHTS] Resources/" + Table + ".txt is missing - every unit is unmeasured this run");
            return;
        }
        foreach (var raw in ta.text.Split('\n'))
        {
            var line = raw.TrimEnd('\r');
            if (line.Length == 0 || line[0] == '#') continue;
            int tab = line.IndexOf('\t');
            if (tab <= 0) continue;
            string model = line.Substring(0, tab).Trim();
            string val = line.Substring(tab + 1).Trim();
            float h;
            if (val == "UNREAD" || !float.TryParse(val, System.Globalization.NumberStyles.Float,
                                                   System.Globalization.CultureInfo.InvariantCulture, out h))
            {
                unread.Add(model);
                continue;
            }
            rows[model] = h;
        }
        Debug.Log("[TKHEIGHTS] table loaded: " + rows.Count + " authored height(s), " + unread.Count + " unread");
    }

    // The model name a spawned unit reports carries the "Models/" root; the table is keyed without it.
    public static string Key(string model)
    {
        if (string.IsNullOrEmpty(model)) return "";
        return model.StartsWith("Models/") ? model.Substring(7) : model;
    }

    // The authored height in metres, or 0 when the table has no number for this model. 0 means
    // "not known", never "zero tall" - callers must treat it as a gap and say so.
    public static float HeightOf(string model)
    {
        Load();
        string k = Key(model);
        float h;
        if (rows.TryGetValue(k, out h)) return h;
        if (reported.Add(k))
            Debug.Log("[TKHEIGHTS] no authored height for '" + k + "'" +
                      (unread.Contains(k) ? " (row says UNREAD: the generator could not read that file)"
                                          : " (no row: add it to tools/unit_heights.py and regenerate)"));
        return 0f;
    }
}
