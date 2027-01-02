using UnityEngine;
using UnityEngine.UI;
using UnityEngine.Events;

// Procedural Clash-Royale-style UI: chunky rounded panels, gold/blue palette, Arabic labels.
public static class UiFactory
{
    public static readonly Color Navy = new Color(0.05f,0.12f,0.30f);
    public static readonly Color Blue = new Color(0.10f,0.35f,0.85f);
    public static readonly Color Sky  = new Color(0.25f,0.65f,1.00f);
    public static readonly Color Gold = new Color(1.00f,0.78f,0.15f);
    public static readonly Color GoldDark = new Color(0.85f,0.55f,0.05f);
    public static readonly Color Green = new Color(0.25f,0.80f,0.30f);
    // Adam: green is not a pressable colour. One solid gold per screen for the action
    // that moves the player forward; navy with a gold edge for every other pressable
    // control; quiet navy for the ones that only dismiss. Green stays in the palette
    // for bars and numbers, never for a button face.
    public static readonly Color BtnSecondary = new Color(0.10f,0.16f,0.30f);
    public static readonly Color BtnQuiet = new Color(0.16f,0.22f,0.34f);
    public static readonly Color BtnOnGold = new Color(0.10f,0.14f,0.24f);
    public static readonly Color Red = new Color(0.90f,0.25f,0.25f);
    public static readonly Color Cream = new Color(1f,0.97f,0.90f);
    public static readonly Color Panel = new Color(0.08f,0.18f,0.42f,0.96f);
    public static readonly Color PanelLight = new Color(0.15f,0.30f,0.62f,0.96f);

    static Font _bold, _regular, _latin;
    static Font Fallback(){ return Resources.GetBuiltinResource<Font>("LegacyRuntime.ttf"); }
    // Instinct 189510 + 189513: TK is pinned on every surface and there is
    // no fallback anywhere -- the raw Noto Kufi builds carry no Latin and
    // none of . + - : % ! ( ) and were the real cause of the squares, and a
    // fallback that silently draws squares is worse than no fallback. The
    // raw Noto files are removed from the tree entirely (189513) and
    // BuildScript.RequireTkFonts fails the build if TK is missing, so a
    // shipped build can never reach this. If a TK asset ever fails to load
    // anyway, that is an error to fix, not a reason to draw in another
    // face: throw loud instead of substituting. Proof31 asserts
    // Bold/Regular really are TK-Bold/TK-Regular.
    static Font LoadTk(string path){
        var f = Resources.Load<Font>(path);
        if(f==null) throw new System.InvalidOperationException(
            "FONT MISSING: "+path+" did not load; TK must ship in Resources/Fonts (no fallback by design, Instinct 189513)");
        return f;
    }
    public static Font Bold { get { if(_bold==null) _bold = LoadTk("Fonts/TK-Bold"); return _bold; } }
    public static Font Regular { get { if(_regular==null) _regular = LoadTk("Fonts/TK-Regular"); return _regular; } }
    // World-space text (building info labels, hit numbers, coin popups) is a
    // surface too: same TK, and the renderer must take the font's own
    // material or the glyphs sample the wrong atlas.
    public static void ApplyWorldFont(TextMesh tm, bool bold = true){
        if(tm==null) return;
        tm.font = bold ? Bold : Regular;
        var mr = tm.GetComponent<MeshRenderer>();
        if(mr!=null && tm.font!=null) mr.sharedMaterial = tm.font.material;
    }
    // Latin + punctuation carrier: Unity's built-in font has all of it, no asset needed.
    public static Font Latin { get { if(_latin==null) _latin = Resources.Load<Font>("Fonts/TK-Latin") ?? Fallback(); return _latin; } }

    // Adam: a character the font does not carry is drawn as an empty box on the phone.
    // The Noto Kufi Arabic builds that ship from Google's static download carry no Latin
    // letters and none of . + - : % ! ( ) — so costs, timers, separators and the whole
    // English table came out as boxes. Never assume: ask the font about every character
    // before it draws, and if it cannot draw the string, draw it in the font that can.
    static readonly System.Collections.Generic.HashSet<string> fontWarned=new System.Collections.Generic.HashSet<string>();
    public static bool CanDraw(Font f,string s){
        if(f==null) return false;
        if(string.IsNullOrEmpty(s)) return true;
        for(int i=0;i<s.Length;i++){
            char ch=s[i];
            if(ch=='\n'||ch=='\r'||ch==' '||ch=='\t') continue;
            if(!f.HasCharacter(ch)) return false;
        }
        return true;
    }
    // Instinct 189760: no unicode symbol in text, ever. TK-Bold and
    // TK-Regular carry the same 1558-glyph cmap; a character outside it
    // is a square on the player's screen no matter which label holds it.
    // Returns the distinct offending characters (empty = clean), so the
    // proof can name them by codepoint instead of printing squares.
    public static string MissingFromTk(string s){
        if(string.IsNullOrEmpty(s)) return "";
        string bad="";
        for(int i=0;i<s.Length;i++){
            char ch=s[i];
            if(ch=='\n'||ch=='\r'||ch==' '||ch=='\t') continue;
            if(Bold.HasCharacter(ch)&&Regular.HasCharacter(ch)) continue;
            if(bad.IndexOf(ch)<0) bad+=ch;
        }
        return bad;
    }
    // World width of a TextMesh string at the given fontSize/characterSize,
    // summed from the font's own advances, so a word label can size its
    // backing quad to the word instead of the symbol it replaced.
    public static float WorldTextWidth(string s,int fontSize,float characterSize){
        if(string.IsNullOrEmpty(s)) return 0f;
        float px=0f;
        for(int i=0;i<s.Length;i++){
            CharacterInfo ci;
            px+=Bold.GetCharacterInfo(s[i],out ci,fontSize)?ci.advance:fontSize*0.5f;
        }
        return px*characterSize/10f;
    }
    // The coin itself, as a sprite quad in the world: the same icon_gold
    // the top bar and price buttons already use, cropped to its measured
    // alpha bbox (39,35)-(472,476) of the 512 source. One currency, one
    // icon (Kesho 2026-12-29). A drawn circle glyph is not a coin and TK
    // has no circle to draw anyway (189760).
    static Material _coinMat;
    public static GameObject WorldCoin(Transform parent,Vector3 pos,float height){
        if(_coinMat==null){
            var sh=Shader.Find("Sprites/Default");
            _coinMat=sh!=null?new Material(sh):new Material(Shader.Find("Unlit/Transparent"));
            _coinMat.mainTexture=Resources.Load<Texture2D>("Textures/icon_gold");
            _coinMat.mainTextureOffset=new Vector2(39f/512f,35f/512f);
            _coinMat.mainTextureScale=new Vector2(434f/512f,442f/512f);
        }
        var go=GameObject.CreatePrimitive(PrimitiveType.Quad);
        go.name="CoinSprite";
        Object.Destroy(go.GetComponent<Collider>());
        go.transform.SetParent(parent,false);
        go.transform.localPosition=pos;
        go.transform.localScale=new Vector3(height*355f/461f,height,1f);
        var mr=go.GetComponent<MeshRenderer>();
        mr.sharedMaterial=_coinMat;
        mr.shadowCastingMode=UnityEngine.Rendering.ShadowCastingMode.Off;
        return go;
    }
    public static Font FontFor(string text,bool bold){
        Font main=bold?Bold:Regular;
        if(CanDraw(main,text)) return main;
        Font alt=Latin;
        if(CanDraw(alt,text)){
            if(fontWarned.Add(text)) Debug.LogWarning("FONT FALLBACK: '"+main.name+"' cannot draw \""+text+"\"; drawn in '"+alt.name+"'");
            return alt;
        }
        if(fontWarned.Add(text)) Debug.LogError("FONT MISSING: no loaded font can draw \""+text+"\"");
        return main;
    }
    // remembers whether a label is bold, so SetText can re-pick the font when text changes
    public class BoldFlag : MonoBehaviour { public bool bold; }
    // remembers a label's base font size, so SetText can refit real text (189001)
    public class BaseFontSize : MonoBehaviour { public int size; }


    // ---------- top band (v3.2) ----------
    // 112 real px at 2400x1080. The canvas reference is 2048x932 with match 0.5, so the
    // scale factor on a 2400x1080 phone is sqrt((2400/2048)*(1080/932)) = 1.16533 and the
    // band is 112/1.16533 = 96.1 canvas units tall.
    public const float BandUnits = 96.1f;
    public static readonly Color RimInk = new Color(8f/255f,6f/255f,4f/255f,235f/255f);
    static Sprite _scrim;
    public static Sprite TopScrimSprite {
        get {
            if (_scrim != null) return _scrim;
            const int h = 224;                       // 2 rows per band pixel, so the ramp is smooth
            var tex = new Texture2D(1,h,TextureFormat.RGBA32,false);
            tex.wrapMode = TextureWrapMode.Clamp;
            for(int row=0;row<h;row++){
                float py = (h-1-row) * (112f/(h-1));  // real px from the top edge
                float t = Mathf.Clamp01((py/112f - 0.30f)/0.70f);
                float a = 236f/255f * Mathf.Pow(1f - t, 1.25f);
                tex.SetPixel(0,row,new Color(10f/255f,8f/255f,6f/255f,a));
            }
            tex.Apply();
            _scrim = Sprite.Create(tex,new Rect(0,0,1,h),new Vector2(.5f,.5f),100f,0,SpriteMeshType.FullRect);
            return _scrim;
        }
    }
    // The scrim is a shadow, not a drawn object: no border, no panel sprite, no line.
    public static Image TopScrim(Transform parent){
        var rt = Rect(parent,"TopScrim",new Vector2(.5f,1),new Vector2(0,-BandUnits*0.5f),new Vector2(2400,BandUnits));
        var img = rt.gameObject.AddComponent<Image>();
        img.sprite = TopScrimSprite; img.type = Image.Type.Simple; img.color = Color.white;
        img.raycastTarget = false;
        return img;
    }
    // Muse's condition: the fill alone is 1.03:1 against the brightest sand, so all of the
    // legibility is the rim. 2 px outline at RGB 8,6,4 alpha 235, plus a second, wider pass
    // at lower alpha to stand in for the 5 px blur that Unity's Outline/Shadow cannot do.
    public static void Rim(Graphic g){
        if(g==null) return;
        var a = g.gameObject.AddComponent<Outline>();
        a.effectColor = RimInk; a.effectDistance = new Vector2(1.7f,-1.7f);
        var b = g.gameObject.AddComponent<Outline>();
        b.effectColor = new Color(8f/255f,6f/255f,4f/255f,150f/255f); b.effectDistance = new Vector2(3.4f,-3.4f);
    }
    public static Text BandLabel(Transform parent,string text,int size,Color color,Vector2 anchor,Vector2 pos,Vector2 box){
        var t = Label(parent,text,size,color,anchor,pos,box);
        var sh = t.gameObject.GetComponent<Shadow>();
        if(sh!=null){ sh.effectColor = new Color(0,0,0,0.55f); sh.effectDistance = new Vector2(0,-3f); }
        Rim(t);
        return t;
    }

    static Sprite _rounded;
    public static Sprite Rounded {
        get {
            if (_rounded != null) return _rounded;
            int s = 128, r = 28;
            var tex = new Texture2D(s,s,TextureFormat.RGBA32,false);
            for(int y=0;y<s;y++) for(int x=0;x<s;x++){
                int dx = Mathf.Max(r-x, x-(s-1-r), 0);
                int dy = Mathf.Max(r-y, y-(s-1-r), 0);
                float d = Mathf.Sqrt(dx*dx+dy*dy);
                float a = Mathf.Clamp01(r - d + 0.5f);
                tex.SetPixel(x,y,new Color(1,1,1,a));
            }
            tex.Apply();
            _rounded = Sprite.Create(tex,new Rect(0,0,s,s),new Vector2(.5f,.5f),100f,0,SpriteMeshType.FullRect,new Vector4(r,r,r,r));
            return _rounded;
        }
    }

    // ---------- v3.9.12 (Instinct, 25 Dec): the primitive the HUD spec draws with ----------
    // The spec draws every element as fill + radius N + rim colour W, and this file had none of the
    // three. Rounded above is ONE shared sprite with a single 28 px corner, so every element came out
    // with the same corner; Rim() is a fixed dark-ink Outline with no colour or width argument, so a
    // gold rim could not be drawn at all. The spec asks for seven radii (14, 16, 20, 12, 10, 8, 4)
    // and a GOLD_D rim on most panels.
    //
    // The rim here is a real shape, not an Outline: an Outline offsets a copy of the graphic, so on a
    // rounded corner it draws a hard edge that does not follow the curve. The rim is the outer image
    // and the fill sits inset by rimW, which means the border follows the radius exactly.
    static readonly System.Collections.Generic.Dictionary<int,Sprite> _radiusSprites =
        new System.Collections.Generic.Dictionary<int,Sprite>();

    // a 9-slice sprite with an exact corner radius in canvas units, built once per radius
    public static Sprite RadiusSprite(int radius){
        if(radius<1) radius=1;
        Sprite sp;
        if(_radiusSprites.TryGetValue(radius,out sp)&&sp!=null) return sp;
        int r=radius, s=r*2+4;                       // one texel of padding so the curve is not clipped
        var tex=new Texture2D(s,s,TextureFormat.RGBA32,false);
        tex.wrapMode=TextureWrapMode.Clamp;
        for(int y=0;y<s;y++) for(int x=0;x<s;x++){
            float cx=Mathf.Clamp(x,r,s-1-r), cy=Mathf.Clamp(y,r,s-1-r);
            float dx=x-cx, dy=y-cy;
            float d=Mathf.Sqrt(dx*dx+dy*dy);
            tex.SetPixel(x,y,new Color(1f,1f,1f,Mathf.Clamp01(r+0.5f-d)));
        }
        tex.Apply();
        sp=Sprite.Create(tex,new Rect(0,0,s,s),new Vector2(.5f,.5f),100f,0,SpriteMeshType.FullRect,
                         new Vector4(r,r,r,r));
        _radiusSprites[radius]=sp;
        return sp;
    }

    // fill + radius + optional rim, in canvas units. rimW<=0 (or rim==null) draws no rim and the
    // fill is the full size. The named object is always the outer container, so object names stay the
    // durable key; the fill is "<name>_Fill" and is what the eye sees.
    public static RectTransform RoundedPanel(Transform parent,string name,Vector2 anchor,Vector2 pos,Vector2 size,
                                             int radius,Color fill,Color? rim=null,float rimW=0f)
    {
        var outer=Rect(parent,name,anchor,pos,size);
        bool hasRim = rim!=null && rimW>0f;
        if(hasRim){
            var oi=outer.gameObject.AddComponent<Image>();
            oi.sprite=RadiusSprite(radius); oi.type=Image.Type.Sliced;
            oi.color=rim.Value; oi.raycastTarget=false;
        }
        var inner=Rect(outer,name+"_Fill",new Vector2(.5f,.5f),Vector2.zero,
                       hasRim?new Vector2(size.x-rimW*2f,size.y-rimW*2f):size);
        var ii=inner.gameObject.AddComponent<Image>();
        ii.sprite=RadiusSprite(hasRim?Mathf.Max(1,radius-Mathf.RoundToInt(rimW)):radius);
        ii.type=Image.Type.Sliced; ii.color=fill; ii.raycastTarget=false;
        return outer;
    }

    // ---------- 2026-12-26 (Instinct 187145): the flat dark-card primitive ----------
    // Adam rejected the old kit's look (saturated shiny blue, gradients, gold corner
    // diamonds). The approved render is flat dark cards: charcoal fill with no blue
    // saturation, rounded corners, ONE thin muted-gold rim, no gradient, no corner
    // ornament. RoundedPanel already draws fill+radius+rim; what was missing was
    // this palette and a named entry point so callers stop passing kit colours.
    public static readonly Color FlatCardFill     = new Color(0.09f,0.10f,0.13f,0.98f); // #171A21
    public static readonly Color FlatCardFillDeep = new Color(0.06f,0.07f,0.09f,0.98f); // #0F1217
    public static readonly Color FlatGoldRim      = new Color(0.72f,0.58f,0.28f,1f);    // muted, thin only
    public static readonly Color FlatPaleGold     = new Color(0.92f,0.82f,0.55f,1f);    // active tab face
    public static readonly Color FlatOnPaleGold   = new Color(0.12f,0.10f,0.06f,1f);    // dark text on it
    public static readonly Color FlatGreen        = new Color(0.16f,0.55f,0.28f,1f);    // ArmyAll bar
    public const float FlatRimW = 1.5f;
    // dark flat card, thin gold rim, no gradient/ornament. Fill child is "<name>_Fill".
    public static RectTransform DarkFlatCard(Transform parent,string name,Vector2 anchor,Vector2 pos,
                                             Vector2 size,int radius=14)
    {
        return RoundedPanel(parent,name,anchor,pos,size,radius,FlatCardFill,FlatGoldRim,FlatRimW);
    }
    // flat green pill (ArmyAll): fully rounded ends, no rim at all.
    public static RectTransform FlatGreenPill(Transform parent,string name,Vector2 anchor,Vector2 pos,Vector2 size)
    {
        return RoundedPanel(parent,name,anchor,pos,size,Mathf.RoundToInt(size.y*0.5f),FlatGreen);
    }

    static System.Collections.Generic.Dictionary<string,Sprite> _tex=new System.Collections.Generic.Dictionary<string,Sprite>();
    public static Sprite TexSprite(string name,int border=36)
    {
        Sprite sp; if(_tex.TryGetValue(name,out sp)) return sp;
        var t=Resources.Load<Texture2D>("Textures/"+name);
        if(t==null) return Rounded;
        sp=Sprite.Create(t,new Rect(0,0,t.width,t.height),new Vector2(.5f,.5f),100f,0,SpriteMeshType.FullRect,
            new Vector4(border,border,border,border));
        _tex[name]=sp; return sp;
    }
    // full-bleed cinematic key art background (+ optional dark veil for readability)
    public static Image ArtBg(Transform parent,float veil=0f,string tex="keyart")
    {
        var rt=Rect(parent,"KeyArt",Vector2.zero,Vector2.one,Vector2.zero,Vector2.zero);
        var img=rt.gameObject.AddComponent<Image>();
        var t=Resources.Load<Texture2D>("Textures/"+tex);
        if(t!=null) img.sprite=Sprite.Create(t,new Rect(0,0,t.width,t.height),new Vector2(.5f,.5f),100f);
        img.raycastTarget=false;
        if(veil>0f) FullPanel(parent,"Veil",new Color(0.02f,0.04f,0.12f,veil)).raycastTarget=false;
        return img;
    }
    // ornate gold-framed title logo block
    public static void TitleLogo(Transform parent,Vector2 anchor,Vector2 pos,float scale=1f)
    {
        // Approved 2027-01-02 (main, 14:37 EET): the dark plate behind the title is gone - Kesho
        // called it the worst part of the old logo. What is left is the Arabic title in gold, a
        // thin rule with a diamond at its centre under it, and TOWER KINGDOM small and
        // letter-spaced below the rule. Order and proportions are the approved render's.
        var block=Rect(parent,"TitleBlock",anchor,pos,new Vector2(860*scale,206*scale));
        if(Loc.Rtl){
            Label(block,Loc.T("game.title"),Mathf.RoundToInt(58*scale),Gold,
                  new Vector2(.5f,1),new Vector2(0,-58*scale),new Vector2(840*scale,86*scale));
        }
        // the rule: two hairlines either side of the diamond, so the diamond sits ON the line
        float ruleW=210*scale;
        PanelImg(block,"RuleL",new Vector2(.5f,1),new Vector2(-(ruleW*0.5f+18*scale),-132*scale),
                 new Vector2(ruleW-36*scale,2*scale),Gold).raycastTarget=false;
        PanelImg(block,"RuleR",new Vector2(.5f,1),new Vector2(ruleW*0.5f+18*scale,-132*scale),
                 new Vector2(ruleW-36*scale,2*scale),Gold).raycastTarget=false;
        var dia=PanelImg(block,"Dia",new Vector2(.5f,1),new Vector2(0,-132*scale),
                         new Vector2(16*scale,16*scale),Gold);
        dia.sprite=CircleSprite(); dia.transform.localRotation=Quaternion.Euler(0,0,45);
        Label(block,"T O W E R   K I N G D O M",Mathf.RoundToInt(19*scale),
              new Color(0.94f,0.90f,0.82f),new Vector2(.5f,1),new Vector2(0,-168*scale),
              new Vector2(840*scale,30*scale));
    }
    // The approved logo art, placed by the drawing's own pixel coordinates on the 2048x932 canvas
    // (main, 2027-01-02 14:40 EET). The glow is baked into the two background files at exactly this
    // spot, so the position is part of the design: it is not re-anchored, and it is never scaled to
    // fit an anchor - the whole canvas scales instead, the same way the backgrounds are drawn.
    public static Image LogoArt(Transform parent,string tex,float x,float y,float w,float h)
    {
        var rt=Rect(parent,"LogoArt",new Vector2(0,1),new Vector2(x+w*0.5f,-(y+h*0.5f)),new Vector2(w,h));
        var img=rt.gameObject.AddComponent<Image>();
        var t=Resources.Load<Texture2D>("Textures/"+tex);
        if(t!=null){ img.sprite=Sprite.Create(t,new Rect(0,0,t.width,t.height),new Vector2(.5f,.5f),100f); img.color=Color.white; }
        else { img.color=new Color(1f,0f,1f,1f); Debug.LogError("UI SPRITE MISSING: Textures/"+tex); }
        img.raycastTarget=false;
        return img;
    }
    static string BtnTex(Color bg)
    {
        if(bg.r>0.8f&&bg.g>0.6f&&bg.b<0.35f) return "ui_btn_gold";
        if(bg.g>0.55f&&bg.r<0.55f) return "ui_btn_green";
        if(bg.r>0.7f&&bg.g<0.45f&&bg.b<0.45f) return "ui_btn_red";
        if(bg.r>0.35f&&bg.b>0.55f&&bg.g<0.45f) return "ui_btn_purple";
        return "ui_btn_blue";
    }

    public static RectTransform Rect(Transform parent, string name, Vector2 anchorMin, Vector2 anchorMax, Vector2 offsetMin, Vector2 offsetMax)
    {
        var go = new GameObject(name, typeof(RectTransform));
        go.transform.SetParent(parent,false);
        var rt = go.GetComponent<RectTransform>();
        rt.anchorMin = anchorMin; rt.anchorMax = anchorMax;
        rt.offsetMin = offsetMin; rt.offsetMax = offsetMax;
        return rt;
    }
    public static RectTransform Rect(Transform parent, string name, Vector2 anchor, Vector2 pos, Vector2 size)
    {
        var rt = Rect(parent,name,anchor,anchor,Vector2.zero,Vector2.zero);
        rt.anchoredPosition = pos; rt.sizeDelta = size;
        return rt;
    }

    public static Image PanelImg(Transform parent, string name, Vector2 anchor, Vector2 pos, Vector2 size, Color color)
    {
        var rt = Rect(parent,name,anchor,pos,size);
        var img = rt.gameObject.AddComponent<Image>();
        bool panelish = color.b>color.r+0.08f && color.r<0.35f && color.a>0.8f;
        img.sprite = panelish ? TexSprite("ui_panel") : Rounded;
        img.type = Image.Type.Sliced; img.color = panelish ? new Color(1,1,1,color.a) : color;
        // raised 3D panel: dark outline + drop shadow, Clash-Royale style
        var ol = rt.gameObject.AddComponent<Outline>();
        ol.effectColor = new Color(0,0,0,0.38f); ol.effectDistance = new Vector2(2.5f,-3.5f);
        var sh = rt.gameObject.AddComponent<Shadow>();
        sh.effectColor = new Color(0,0,0,0.30f); sh.effectDistance = new Vector2(0,-5f);
        return img;
    }
    // thick darker bottom edge + top highlight strip = chunky 3D button face
    public static void Add3DEdge(Transform btn, Vector2 size, Color bg)
    {
        var edge = PanelImg(btn,"Edge3D",new Vector2(.5f,0),new Vector2(0,7),new Vector2(size.x-10,15),
            Color.Lerp(bg,Color.black,0.42f));
        edge.raycastTarget = false;
        var hi = PanelImg(btn,"Highlight3D",new Vector2(.5f,1),new Vector2(0,-8),new Vector2(size.x-18,11),
            new Color(1f,1f,1f,0.34f));
        hi.raycastTarget = false;
    }
    public static Image FullPanel(Transform parent, string name, Color color)
    {
        var rt = Rect(parent,name,Vector2.zero,Vector2.one,Vector2.zero,Vector2.zero);
        var img = rt.gameObject.AddComponent<Image>();
        img.color = color;
        return img;
    }

    public static Text Label(Transform parent, string text, int size, Color color, Vector2 anchor, Vector2 pos, Vector2 box,
                             TextAnchor align = TextAnchor.MiddleCenter, bool bold = true, bool singleLine = false)
    {
        // v3.9 Muse: anchoredPosition is positive UP, while every caller measures y down from the
        // top edge. With an anchor on the top edge a positive y therefore drew the label above the
        // screen instead of below the edge, which is where the faction card name went.
        if(anchor.y>0.5f && pos.y>0f) pos.y=-pos.y;
        var rt = Rect(parent,"Label",anchor,pos,box);
        var t = rt.gameObject.AddComponent<Text>();
        rt.gameObject.AddComponent<BoldFlag>().bold=bold;
        rt.gameObject.AddComponent<BaseFontSize>().size=size; // 189001: SetText refits from this
        t.font = FontFor(text,bold);
        t.fontSize = size; t.color = color; t.alignment = align;
        // Wrap clamps preferredWidth to the box, so the shrink-to-fit below thought the text
        // already fitted and left it wrapped: "Upgrade" became "Upgrad"/"e" on a 142-wide button.
        // singleLine keeps the text on one line, where preferredWidth is the real width and the
        // refit can shrink it to fit.
        t.horizontalOverflow = singleLine ? HorizontalWrapMode.Overflow : HorizontalWrapMode.Wrap;
        t.verticalOverflow = VerticalWrapMode.Overflow;
        t.lineSpacing = 0.80f; // Noto Kufi line box is ~1.9x font size; tighten so lines never collide
        t.raycastTarget = false;
        t.text = ArabicShaper.Shape(text);
        // v3.8 Muse: full text, never abbreviated and never truncated, so the font gives way
        // instead. This fits BOTH axes. The old shrink only ran for single-line labels, so any
        // label that wrapped because of its box was left at full size, and with
        // VerticalWrapMode.Overflow it drew straight out of its button or its frame: the forge
        // button's "iron" under the edge, "Restart the battle" past its button, "Close and
        // return to the battle" outside its frame, "Full battalion" off the screen.
        int fs=size;
        while(fs>15){
            t.fontSize=fs;
            if(t.preferredWidth<=box.x+0.5f && t.preferredHeight<=box.y+0.5f) break;
            fs--;
        }
        t.fontSize=fs;
        // Adam: the shrink has a floor of 15 px, so a long enough line still spills out of its
        // box and draws outside the panel. A box-against-box overlap test never sees that,
        // because the box is inside and the text is not. Say it, once, with the numbers.
        if(t.preferredWidth>box.x+1f)
            Debug.LogWarning("TEXT OVERFLOW: \""+text+"\" needs "+Mathf.RoundToInt(t.preferredWidth)+" px in a "+Mathf.RoundToInt(box.x)+" px box");
        var sh = rt.gameObject.AddComponent<Shadow>();
        sh.effectColor = new Color(0,0,0,0.45f); sh.effectDistance = new Vector2(2,-3);
        return t;
    }
    public static void SetText(Text t, string text){
        if(t==null) return;
        var bf=t.GetComponent<BoldFlag>();
        if(bf!=null) t.font=FontFor(text,bf.bold);
        t.text = ArabicShaper.Shape(text);
        // Instinct 189001 point 9: labels are often created empty and
        // filled later (building detail body), so Label's shrink-to-fit
        // never ran on the real text and it drew cut/overflowing.
        // Refit here from the label's base size (stored at creation)
        // down to the same 15 floor, against its own box.
        var baseFs=t.GetComponent<BaseFontSize>();
        if(baseFs!=null){
            var box=t.rectTransform.sizeDelta;
            int fs=baseFs.size;
            while(fs>15){
                t.fontSize=fs;
                if(t.preferredWidth<=box.x+0.5f && t.preferredHeight<=box.y+0.5f) break;
                fs--;
            }
            t.fontSize=fs;
        }
    }

    public static Button MakeButton(Transform parent, string text, int fontSize, Color bg, Color fg,
                                    Vector2 anchor, Vector2 pos, Vector2 size, UnityAction onClick)
    {
        // drop shadow slab + chunky 3D face with bevel edge and highlight
        var shadow = PanelImg(parent,"BtnShadow",anchor,pos+new Vector2(0,-9),size,new Color(0,0,0,0.42f));
        shadow.raycastTarget=false;
        var img = PanelImg(parent,"Button",anchor,pos,size,bg);
        img.sprite = TexSprite(BtnTex(bg)); img.color = Color.white;
        if(bg==BtnSecondary){ // outlined gold: same weight as the primary, none of its fill
            var goldEdge=img.gameObject.GetComponent<Outline>();
            if(goldEdge!=null){ goldEdge.effectColor=Gold; goldEdge.effectDistance=new Vector2(3f,-3f); }
        }
        var sync = shadow.gameObject.AddComponent<ActiveSync>(); sync.target = img.gameObject;
        var btn = img.gameObject.AddComponent<Button>();
        img.gameObject.AddComponent<PressFx>();
        btn.targetGraphic = img;
        var cols = btn.colors;
        cols.highlightedColor = new Color(1.12f,1.12f,1.12f,1f);
        cols.pressedColor = new Color(0.78f,0.78f,0.78f,1f);
        cols.disabledColor = new Color(0.42f,0.45f,0.52f,0.92f); // greyed, not tinted: a disabled button must read as off
        btn.colors = cols;
        if (onClick != null) btn.onClick.AddListener(onClick);
        if (!string.IsNullOrEmpty(text))
            Label(img.transform,text,fontSize,fg,new Vector2(.5f,.5f),Vector2.zero,
                  new Vector2(Mathf.Max(40f,size.x-36f),size.y));
        return btn;
    }

    // gold coin / gem / crown drawn from primitives (no emoji dependence)
    public static void Coin(Transform parent, Vector2 anchor, Vector2 pos, float d)
    {
        var img = PanelImg(parent,"Coin",anchor,pos,new Vector2(d,d),Gold);
        img.sprite = CircleSprite();
        var inner = PanelImg(img.transform,"CoinIn",new Vector2(.5f,.5f),Vector2.zero,new Vector2(d*0.68f,d*0.68f),new Color(1f,0.88f,0.35f));
        inner.sprite = CircleSprite();
    }
    public static void Gem(Transform parent, Vector2 anchor, Vector2 pos, float d)
    {
        var img = PanelImg(parent,"Gem",anchor,pos,new Vector2(d,d),new Color(0.2f,0.9f,0.55f));
        img.sprite = CircleSprite();
        img.transform.localRotation = Quaternion.Euler(0,0,45);
    }

    // ---- drawn resource icons (gold coins / wood / iron / food / mana), no text labels ----
    static System.Collections.Generic.Dictionary<string,Sprite> _resIcons=new System.Collections.Generic.Dictionary<string,Sprite>();
    // 2026-12-27 residual fix (catalogue-economy audit option a): the 512
    // sources carry transparent padding, so at top-bar size the subject
    // ink was well under the rect. Sprite is cropped to each icon's
    // measured alpha bbox (fractions, Unity bottom-left origin, measured
    // 2026-12-27 from the installed files) - same technique as the
    // catalogue's BldIconUv. Kinds not listed keep the full frame.
    static readonly System.Collections.Generic.Dictionary<string,Rect> ResIconUv=
        new System.Collections.Generic.Dictionary<string,Rect>{
        {"gold",  new Rect(0.076f,0.068f,0.848f,0.863f)},   // icon_gold v2 (flat coin stack) alpha bbox
        {"elixir",new Rect(0.201f,0.096f,0.598f,0.824f)},   // the potion is tall and narrow; without its
                                                            // own bbox it draws small in a 46-unit cell
        {"wood",  new Rect(0.068f,0.049f,0.863f,0.902f)},
        {"iron",  new Rect(0.049f,0.102f,0.900f,0.797f)},
        {"mana",  new Rect(0.309f,0.049f,0.383f,0.900f)},
        {"heart", new Rect(0.051f,0.072f,0.898f,0.857f)},
        {"water", new Rect(0.049f,0.049f,0.900f,0.902f)},
        {"meat",  new Rect(0.049f,0.084f,0.900f,0.834f)},
        {"fish",  new Rect(0.049f,0.111f,0.902f,0.777f)},
        {"meals", new Rect(0.049f,0.102f,0.900f,0.799f)},
        {"hammer",new Rect(0.068f,0.049f,0.863f,0.902f)},
    };
    // Elixir icon v2 (Muse, approved 2026-12-29). Building icons are loaded by file name built
    // from the building kind. Two kinds and their icon files disagree on purpose (Kesho via main,
    // 2026-12-30 20:20 EET): the elixir store's icon is icon_elixir.png, and the elixir mine's icon
    // is still icon_goldmine.png and icon_goldmine_dark.png on disk. Renaming a file is a broken
    // reference on every machine that has not pulled, so the map lives here and the files stay.
    // Every other kind is identity.
    public static string IconKind(string kind)
    {
        if(kind=="elixirstore") return "elixir";
        if(kind=="elixirmine") return "goldmine";
        return kind;
    }

    public static Sprite ResourceIcon(string kind)
    {
        Sprite sp; if(_resIcons.TryGetValue(kind,out sp)) return sp;
        var texRes=Resources.Load<Texture2D>("Textures/icon_"+kind); // detailed drawn icons v1.9
        if(texRes!=null){ Rect uv;
            Rect cropPx=ResIconUv.TryGetValue(kind,out uv)
                ? new Rect(uv.x*texRes.width,uv.y*texRes.height,uv.width*texRes.width,uv.height*texRes.height)
                : new Rect(0,0,texRes.width,texRes.height);
            sp=Sprite.Create(texRes,cropPx,new Vector2(.5f,.5f),100f);
            _resIcons[kind]=sp; return sp; }
        int s=128; var tex=new Texture2D(s,s,TextureFormat.RGBA32,false);
        var px=new Color[s*s];
        System.Action<int,int,Color> set=(x,y,c)=>{ if(x>=0&&x<s&&y>=0&&y<s) px[y*s+x]=c; };
        System.Action<float,float,float,float,Color> ell=(cx,cy,rx,ry,c)=>{
            for(int y=0;y<s;y++)for(int x=0;x<s;x++){ float dx=(x-cx)/rx,dy=(y-cy)/ry;
                if(dx*dx+dy*dy<=1f) set(x,y,c); } };
        System.Action<float,float,float,float,Color> ring=(cx,cy,r,w,c)=>{
            for(int y=0;y<s;y++)for(int x=0;x<s;x++){ float d=Mathf.Sqrt((x-cx)*(x-cx)+(y-cy)*(y-cy));
                if(d<=r&&d>=r-w) set(x,y,c); } };
        System.Action<Vector2[],Color> poly=(pts,c)=>{
            for(int y=0;y<s;y++)for(int x=0;x<s;x++){ bool inside=false;
                for(int i=0,j=pts.Length-1;i<pts.Length;j=i++){
                    if(((pts[i].y>y)!=(pts[j].y>y))&&(x<(pts[j].x-pts[i].x)*(y-pts[i].y)/(pts[j].y-pts[i].y)+pts[i].x)) inside=!inside; }
                if(inside) set(x,y,c); } };
        System.Action<float,float,float,float,float,Color> log=(cx,cy,len,r,ang,c)=>{
            float ca=Mathf.Cos(ang),sa=Mathf.Sin(ang);
            for(int y=0;y<s;y++)for(int x=0;x<s;x++){ float dx=x-cx,dy=y-cy;
                float u=dx*ca+dy*sa, v=-dx*sa+dy*ca;
                if(Mathf.Abs(u)<=len/2&&Mathf.Abs(v)<=r) set(x,y,c); }
            ell(cx+ca*len/2,cy+sa*len/2,r,r,new Color(0.92f,0.78f,0.55f));
            ring(cx+ca*len/2,cy+sa*len/2,r*0.62f,3f,new Color(0.62f,0.44f,0.24f));
            ring(cx+ca*len/2,cy+sa*len/2,r*0.30f,3f,new Color(0.62f,0.44f,0.24f)); };
        if(kind=="gold"){
            // pile of shiny coins
            foreach(var c in new[]{new Vector2(38,34),new Vector2(64,28),new Vector2(90,34),new Vector2(50,52),new Vector2(78,52),new Vector2(64,74)}){
                ell(c.x,c.y,24,24,new Color(0.72f,0.45f,0.04f));
                ell(c.x,c.y+2,21,21,new Color(1f,0.78f,0.16f));
                ring(c.x,c.y+2,14,4,new Color(0.85f,0.55f,0.05f));
                ell(c.x-7,c.y+10,6,4,new Color(1f,0.95f,0.62f));
            }
        } else if(kind=="wood"){
            log(60,44,86,15,0.32f,new Color(0.45f,0.28f,0.13f));
            log(62,72,90,16,-0.22f,new Color(0.55f,0.35f,0.17f));
            log(58,98,78,14,0.12f,new Color(0.40f,0.24f,0.11f));
        } else if(kind=="iron"){
            // steel ingots stacked
            poly(new[]{new Vector2(22,38),new Vector2(106,38),new Vector2(94,64),new Vector2(34,64)},new Color(0.55f,0.60f,0.68f));
            poly(new[]{new Vector2(34,64),new Vector2(94,64),new Vector2(94,50),new Vector2(34,50)},new Color(0.38f,0.42f,0.50f));
            poly(new[]{new Vector2(36,70),new Vector2(92,70),new Vector2(82,94),new Vector2(46,94)},new Color(0.68f,0.73f,0.82f));
            poly(new[]{new Vector2(46,94),new Vector2(82,94),new Vector2(82,82),new Vector2(46,82)},new Color(0.45f,0.50f,0.60f));
            ell(52,86,10,4,new Color(0.95f,0.97f,1f));
        } else if(kind=="food"){
            // meat drumstick
            ell(56,72,36,32,new Color(0.72f,0.22f,0.14f));
            ell(46,84,20,15,new Color(0.88f,0.36f,0.24f));
            ell(38,92,9,6,new Color(1f,0.62f,0.48f));
            log(88,40,44,9,-0.8f,new Color(0.96f,0.92f,0.82f));
            ell(104,24,12,12,new Color(0.96f,0.92f,0.82f));
            ell(92,16,11,11,new Color(0.96f,0.92f,0.82f));
        } else if(kind=="hammer"){
            // v2.3 Adam: build tab is a hammer icon like the reference, no text.
            // wooden handle diagonal, steel head + claw at the top
            poly(new[]{new Vector2(30,10),new Vector2(44,4),new Vector2(92,72),new Vector2(78,80)},
                 new Color(0.52f,0.33f,0.15f));
            poly(new[]{new Vector2(36,12),new Vector2(44,8),new Vector2(88,72),new Vector2(80,76)},
                 new Color(0.68f,0.45f,0.22f));
            poly(new[]{new Vector2(52,108),new Vector2(104,124),new Vector2(114,96),new Vector2(96,74),
                       new Vector2(74,84),new Vector2(60,78)},new Color(0.62f,0.68f,0.78f));
            poly(new[]{new Vector2(52,108),new Vector2(104,124),new Vector2(108,110),new Vector2(60,94)},
                 new Color(0.85f,0.90f,0.98f));
            poly(new[]{new Vector2(96,74),new Vector2(114,96),new Vector2(104,100),new Vector2(88,82)},
                 new Color(0.40f,0.45f,0.55f));
            ell(82,96,7,7,new Color(0.30f,0.33f,0.40f));
        } else { // mana crystal
            poly(new[]{new Vector2(64,116),new Vector2(92,72),new Vector2(80,22),new Vector2(48,22),new Vector2(36,72)},
                 new Color(0.30f,0.45f,1f));
            poly(new[]{new Vector2(64,116),new Vector2(80,22),new Vector2(64,22)},new Color(0.55f,0.75f,1f));
            poly(new[]{new Vector2(64,116),new Vector2(48,22),new Vector2(64,22)},new Color(0.16f,0.28f,0.85f));
            ell(56,88,6,14,new Color(0.85f,0.95f,1f));
            ell(28,44,8,8,new Color(0.45f,0.65f,1f));
            ell(100,58,7,7,new Color(0.45f,0.65f,1f));
        }
        tex.SetPixels(px); tex.Apply();
        sp=Sprite.Create(tex,new Rect(0,0,s,s),new Vector2(.5f,.5f),100f);
        _resIcons[kind]=sp; return sp;
    }
    public static Image ResourceIconImg(Transform parent,string kind,Vector2 anchor,Vector2 pos,float d)
    {
        var rt=Rect(parent,"ResIcon_"+kind,anchor,pos,new Vector2(d,d));
        var img=rt.gameObject.AddComponent<Image>();
        // icon-surfaces fixes (staged 2026-12-26): preserveAspect, like UnitIconImg --
        // gold/wood/iron/mana files are non-square and stretched in the square rect.
        img.sprite=ResourceIcon(kind); img.preserveAspect=true; img.raycastTarget=false;
        var sh=rt.gameObject.AddComponent<Shadow>();
        sh.effectColor=new Color(0,0,0,0.45f); sh.effectDistance=new Vector2(2,-3);
        return img;
    }
    // ---- flat 2D unit icons (2026-12-26, Instinct 187260) ----
    // Adam rejected the mini 3D model renders in the side bar / training
    // cards (faded, unclear, cropped when the card narrows). Units now use
    // clean flat icons (Textures/icon_unit_<kind>.png, drawn by
    // make_flat_unit_icons.py) in the same flat-kit family as the cards.
    static System.Collections.Generic.Dictionary<string,Sprite> _unitIcons=new System.Collections.Generic.Dictionary<string,Sprite>();
    public static Sprite UnitIcon(string kind)
    {
        Sprite sp; if(_unitIcons.TryGetValue(kind,out sp)) return sp;
        var tex=Resources.Load<Texture2D>("Textures/icon_unit_"+kind);
        if(tex==null) return null;
        sp=Sprite.Create(tex,new Rect(0,0,tex.width,tex.height),new Vector2(.5f,.5f),100f);
        _unitIcons[kind]=sp; return sp;
    }
    public static Image UnitIconImg(Transform parent,string kind,Vector2 anchor,Vector2 pos,float d)
    {
        var rt=Rect(parent,"UnitIcon_"+kind,anchor,pos,new Vector2(d,d));
        var img=rt.gameObject.AddComponent<Image>();
        img.sprite=UnitIcon(kind); img.preserveAspect=true; img.raycastTarget=false;
        if(img.sprite==null) img.enabled=false; // icon-surfaces fixes (staged 2026-12-26): no white square for a missing unit icon
        return img;
    }
    static Sprite _circle;
    public static Sprite CircleSprite()
    {
        if (_circle != null) return _circle;
        int s=128; var tex=new Texture2D(s,s,TextureFormat.RGBA32,false);
        for(int y=0;y<s;y++) for(int x=0;x<s;x++){
            float dx=x-s/2f, dy=y-s/2f;
            float a=Mathf.Clamp01(s/2f-Mathf.Sqrt(dx*dx+dy*dy)+0.5f);
            tex.SetPixel(x,y,new Color(1,1,1,a));
        }
        tex.Apply();
        _circle=Sprite.Create(tex,new Rect(0,0,s,s),new Vector2(.5f,.5f),100f);
        return _circle;
    }
}


// Press animation: button sinks into its edge, slight bounce on release.
public class PressFx : MonoBehaviour, UnityEngine.EventSystems.IPointerDownHandler,
    UnityEngine.EventSystems.IPointerUpHandler
{
    Vector3 basePos; bool captured; float bounce;
    RectTransform rt;
    void Awake(){ rt = GetComponent<RectTransform>(); }
    public void OnPointerDown(UnityEngine.EventSystems.PointerEventData e)
    {
        if(!captured){ basePos = rt.anchoredPosition3D; captured = true; }
        rt.anchoredPosition3D = basePos + new Vector3(0,-6f,0);
        transform.localScale = new Vector3(0.97f,0.94f,1f);
    }
    public void OnPointerUp(UnityEngine.EventSystems.PointerEventData e)
    {
        if(captured) rt.anchoredPosition3D = basePos;
        bounce = 1f;
    }
    void Update()
    {
        if(bounce > 0f){
            bounce = Mathf.Max(0f, bounce - Time.unscaledDeltaTime*7f);
            float k = 1f + Mathf.Sin(bounce*Mathf.PI)*0.045f;
            transform.localScale = new Vector3(k,k,1f);
            if(bounce == 0f) transform.localScale = Vector3.one;
        }
    }
}

// Button drop-shadow is a sibling; hide it with its button (no floating dark pills).
public class ActiveSync : MonoBehaviour
{
    public GameObject target;
    void LateUpdate(){ if(target!=null && gameObject.activeSelf!=target.activeSelf) gameObject.SetActive(target.activeSelf); }
}
