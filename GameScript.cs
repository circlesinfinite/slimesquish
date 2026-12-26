using System;
using System.Collections.Generic;
using System.Linq;
using UnityEditor;
using UnityEngine;
using UnityEngine.UI;

// Classes that manage the game inter-scene

public enum LvlState{NotLevel, Normal, Won, Lost, Overflow}
// Used for transferring data in between scenes
public static class GameData{
    public static void InitFromFile(TextAsset textAsset){
        string[] lines = textAsset.text.Replace('\r', '\n').Split('\n', StringSplitOptions.RemoveEmptyEntries);
        foreach (string line in lines){
            string[] lineSplit = line.Split('|');
            
            // 0   1     2       3        4             5      6      7          8
            // ID, name, widths, heights, levelcontent, nodex, nodey, node conn, node conditions
            
            string lvlID = lineSplit[0];

            namesDict[lvlID] = lineSplit[1];
            levelsDict[lvlID] = new Level(lineSplit[2], lineSplit[3], lineSplit[4]);
            nodesDict[lvlID] = new LvlNode(lvlID, lineSplit[5], lineSplit[6], lineSplit[7], lineSplit[8]);
        }

        completed = PlayerPrefs.HasKey("Completed") ? PlayerPrefs.GetString("Completed").Split(",").ToHashSet() : new();
    }

    public static Dictionary<string, string> namesDict = new();
    public static Dictionary<string, Level> levelsDict = new();
    public static Dictionary<string, LvlNode> nodesDict = new();

    public static HashSet<string> completed = new();

    public static string lvlID;
    public static LvlState lvlState = LvlState.NotLevel;
    public static float scrollPos = 0;

    public static void Complete(){
        completed.Add(lvlID);
        PlayerPrefs.SetString("Completed", string.Join(',', completed));
        PlayerPrefs.Save();
    }
}

// FOR LEVELS

// Some extra methods for Vector2Int
static class Vector2IntExtensions{
    public static Vector2Int Cw(this Vector2Int v)
    {
        return new Vector2Int(v.y, -v.x);
    }

    public static Vector2Int Ccw(this Vector2Int v)
    {
        return new Vector2Int(-v.y, v.x);
    }

    public static bool Horiz(this Vector2Int v)
    {
        return v.x != 0 && v.y == 0;
    }

    public static bool Vert(this Vector2Int v)
    {
        return v.x == 0 && v.y != 0;
    }
}

// Class represemting a level
public class Level{
    public HashSet<Tile> tiles;

    //Create the level
    //Parse levelcode parts
    public Level(string widthcode, string heightcode, string contentcode){
        try{
            Dictionary<Vector2Int, Tile> tiledict = new();
            Frac[] widths = widthcode.Split(',').Select(f => new Frac(f)).ToArray();
            Frac[] heights = heightcode.Split(',').Select(f => new Frac(f)).ToArray();
            Vector2Int currpos = Vector2Int.zero;
            foreach(string rowcode in contentcode.Split(';')){
                foreach(string tilecode in rowcode.Split(',')){
                    string data = tilecode[2..];
                    tiledict[currpos] = new Tile(tilecode[0], tilecode[1], data, widths[currpos.x], heights[currpos.y]);
                    
                    if(currpos.x > 0){
                        tiledict[currpos].Link(Vector2Int.left, tiledict[currpos + Vector2Int.left]);
                    }
                    if(currpos.y > 0){
                        tiledict[currpos].Link(Vector2Int.down, tiledict[currpos + Vector2Int.down]);
                    }
                    currpos.x ++;
                }
                currpos.x = 0;
                currpos.y ++;
            }
            tiles = new HashSet<Tile>(tiledict.Values);
        }catch(Exception){
            Debug.Log($"Can't load this level: {widthcode}   {heightcode}   {contentcode}");
        }
    }

    //Deepcopy an existing level
    public Level(Level old){
        Dictionary<Tile, Tile> map = new(){};
        HashSet<Vector2Int> directions = new()
            {Vector2Int.up, Vector2Int.left, Vector2Int.down, Vector2Int.right};

        foreach(Tile tile in old.tiles){
            map[tile] = new(tile.block, tile.floor, tile.data,
                tile.Dim(Vector2Int.right), tile.Dim(Vector2Int.up));
        }

        foreach(Tile tile in old.tiles){
            foreach(Vector2Int dir in directions){
                map[tile].SetN(dir, tile.N(dir) == null ? null : map[tile.N(dir)]);
            }
        }
        tiles = new HashSet<Tile>(map.Values);
    }

    public void Draw(RectTransform lvlCont, Sprite[] sprites){

        Vector2 cnvsize = lvlCont.rect.size;
        Vector2 lvlsize = new Vector2(Length(Vector2Int.right), Length(Vector2Int.up));

        float scale = Math.Min(cnvsize.x / (lvlsize.x+2), cnvsize.y / (lvlsize.y+2));
        
        // Make coords
        foreach(Tile t in tiles.Where(t => t.N(Vector2Int.left) is null)) t.calcXrecur();
        foreach(Tile t in tiles.Where(t => t.N(Vector2Int.down) is null)) t.calcYrecur();

        // Floor icon
        DrawIcon(lvlCont, sprites[1], tiles.Where(t => t.floor == 'w'), lvlsize, scale); // Win
        foreach(string text in tiles.Where(t => t.floor == 'i').Select(t => t.data).Distinct()){ // Info
            DrawIcon(lvlCont, sprites[2], tiles.Where(t => t.floor == 'i' && t.data == text), lvlsize, scale);
        }
        foreach(string iddir in tiles.Where(t => t.floor == 'b').Select(t => t.data).Distinct()){ // Belt
            DrawIcon(lvlCont, sprites[3], tiles.Where(t => t.floor == 'b' && t.data == iddir), lvlsize, scale,
                iddir[0] - '0', iddir[1] - '0');
        }
        foreach(string id in tiles.Where(t => t.floor == 's').Select(t => t.data).Distinct()){ // Switch
            DrawIcon(lvlCont, sprites[4], tiles.Where(t => t.floor == 's' && t.data == id), lvlsize, scale, int.Parse(id));
        }

        // Tiles
        foreach(Tile t in tiles){
            Vector2 size = t.ScreenSize(scale);
            Vector2 pos = t.ScreenPos(lvlsize, scale);

            DrawRectangle(lvlCont, pos, size, t.TileColor());
        }

        // Block icon (player)
        DrawIcon(lvlCont, sprites[0], tiles.Where(t => t.block == 'p'), lvlsize, scale);
    }
    private static GameObject DrawRectangle(RectTransform parent, Vector2 llpos, Vector2 size, Color color){
        GameObject rectObj = new GameObject("Rectangle");
        rectObj.transform.SetParent(parent, false);

        Image image = rectObj.AddComponent<Image>();
        image.color = color;

        RectTransform rectTransform = rectObj.GetComponent<RectTransform>();

        // Position is measured from the center of the parent container
        rectTransform.anchorMin = new Vector2(0.5f, 0.5f);
        rectTransform.anchorMax = new Vector2(0.5f, 0.5f);

        // The rectangle's position point is its lower-left corner
        rectTransform.pivot = new Vector2(0, 0);

        rectTransform.anchoredPosition = llpos;
        rectTransform.sizeDelta = size;

        return rectObj;
    }
    private static void DrawIcon(RectTransform parent, Sprite sprite, IEnumerable<Tile> tiles, Vector2 lvlsize, float scale,
        int tint = 0, int dir = 0){
        if (!tiles.Any()) return;
        
        Vector2 size = new Vector2(scale, scale);
        Vector2 gridCenter = tiles.Select(t =>
            new Vector2(t.x+t.Dim(Vector2Int.right)/2, t.y+t.Dim(Vector2Int.up)/2) * t.Area())
            .Aggregate((a, b) => a+b);
        Vector2 pos = (gridCenter - lvlsize/2) * scale;

        DrawImage(parent, sprite, pos, size, tint, dir);
    }
    public static GameObject DrawImage(RectTransform parent, Sprite sprite, Vector2 center, Vector2 size,
        int tint = 0, int dir = 0){
        GameObject imageObj = new GameObject("Image");
        imageObj.transform.SetParent(parent, false);

        Image image = imageObj.AddComponent<Image>();
        image.sprite = sprite;
        image.preserveAspect = true;
        image.color = new List<Color>{Color.white, Color.cyan, Color.magenta, Color.blue, Color.yellow, Color.green, Color.red}[tint];

        RectTransform rectTransform = imageObj.GetComponent<RectTransform>();

        // Position is measured from the center of the parent container
        rectTransform.anchorMin = new Vector2(0.5f, 0.5f);
        rectTransform.anchorMax = new Vector2(0.5f, 0.5f);

        // The image's position point is its center
        rectTransform.pivot = new Vector2(0.5f, 0.5f);

        rectTransform.anchoredPosition = center;
        rectTransform.sizeDelta = size;
        rectTransform.localRotation = Quaternion.Euler(0, 0, 90*dir);

        return imageObj;
    }

    public Frac Measure(RectTransform lvlCont, Vector2 mouse, Vector2Int dir){
        Vector2 cnvsize = lvlCont.rect.size;
        Vector2 lvlsize = new Vector2(Length(Vector2Int.right), Length(Vector2Int.up));
        float scale = Math.Min(cnvsize.x / (lvlsize.x+2), cnvsize.y / (lvlsize.y+2));
        Tile selection = null;
        
        // Make coords
        foreach(Tile t in tiles.Where(t => t.N(Vector2Int.left) is null)) t.calcXrecur();
        foreach(Tile t in tiles.Where(t => t.N(Vector2Int.down) is null)) t.calcYrecur();

        foreach(Tile t in tiles){
            Vector2 size = t.ScreenSize(scale);
            Vector2 pos = t.ScreenPos(lvlsize, scale);
            Vector2 urcorner = pos + size;

            if (mouse.x >= pos.x && mouse.y >= pos.y && mouse.x < urcorner.x && mouse.y < urcorner.y) selection = t;
        }
        string thing = selection.ToString();

        Tile currtile = selection;
        Frac length = 0;
        while (currtile is not null && currtile.ToString() == thing){
            length += currtile.Dim(dir); currtile = currtile.N(dir);
        }
        currtile = selection.N(-dir);
        Tile lastTile = selection;
        while (currtile is not null && currtile.ToString() == thing){
            length += currtile.Dim(dir); lastTile = currtile; currtile = currtile.N(-dir);
        }

        Vector2 ltsp = lastTile.ScreenPos(lvlsize, scale);
        float thick = 1;

        if (dir.Horiz()) DrawRectangle(lvlCont, new Vector2(ltsp.x, mouse.y-thick/2), new Vector2(length*scale, thick), Color.red);
        if (dir.Vert()) DrawRectangle(lvlCont, new Vector2(mouse.x-thick/2, ltsp.y), new Vector2(thick, length*scale), Color.red);

        return length;
    }

    public ValueTuple<Queue<Level>, string> Input(Vector2Int dir){
        Queue<Level> progress = new();

        // PLAYER PUSH
        // Find the player and its edge of tiles past the player
        HashSet<Tile> player = tiles.Where(t => t.block == 'p').ToHashSet();
        if(player.Count() == 0){throw new Exception("Couldn't find player");}
        HashSet<Tile> pedge = player.Where(t => t.N(dir) != null && t.N(dir).block != 'p').Select(t => t.N(dir)).ToHashSet();
        // Find how far the player should move
        Frac pushlen = pedge.Min(t => Count(t, dir, First(t, dir, "wp"), "-s") <= 1
            ? Count(t, dir, First(t, dir, "wp"), "-") : 1);
        // Pair set of post-move player edge to how much slime each column took
        HashSet<ValueTuple<Tile, Frac>> reinsert = pedge.Select(t => (
            Past(t, dir, "pws-", pushlen),
            Count(t, dir, Past(t, dir, "pws-", pushlen), "s")
        )).ToHashSet();
        // Move player
        foreach(Tile p in player) p.block = '-';
        foreach(ValueTuple<Tile, Frac> s in reinsert){
            Spill(s.Item1.N(-dir), -dir, Past(s.Item1.N(-dir), -dir, "pws-", 1), "pws-", 'p');
        }
        
        Push(reinsert, dir);
        progress.Enqueue(new Level(this));

        // BELTS
        // Get ids of all pressed switches
        List<int> beltids = tiles.Where(t => t.block != '-' && t.floor == 's').Select(t => t.data[0] - '0').Distinct().ToList();
        beltids = beltids
            .GroupBy(id => 
                tiles.Where(t => t.block != '-' && t.floor == 's' && t.data[0] - '0' == id)
                .Select(t => t.Area()).Aggregate((a, b) => a + b) // How much of the switch is covered
            ).Where(g => g.Count() == 1) // Ties = remove
            .OrderByDescending(g => g.Key) // most to least of slime covered
            .Select(g => g.First()).ToList();

        foreach(int id in beltids){
            HashSet<Tile> belt = tiles.Where(t => t.floor == 'b' && t.data[0] - '0' == id).ToHashSet();
            Vector2Int bdir = new List<Vector2Int>{
                Vector2Int.right, Vector2Int.up, Vector2Int.left, Vector2Int.down
            }[belt.First().data[1] - '0'];
            HashSet<Tile> bedge = belt.Where(t => t.N(bdir) != null && !belt.Contains(t.N(bdir))).Select(t => t.N(bdir)).ToHashSet();

            HashSet<ValueTuple<Tile, Frac>> breinsert = bedge.Select(t => (t,
                Count(t.N(-bdir), -bdir, Past(t.N(-bdir), -bdir, "pws-", 1), "s")
            )).ToHashSet();
            foreach(Tile t in belt.Where(t => t.block == 's')) t.block = '-';

            HashSet<ValueTuple<Tile, Frac>> unblockedbreinsert = new();
            foreach(ValueTuple<Tile, Frac> s in breinsert){
                if (s.Item1.block == 'w' || s.Item1.block == 'p'){ // Blocked
                    Tile t = s.Item1.N(-bdir);
                    Spill(t, -bdir, Past(t, -bdir, "-", s.Item2), "-", 's');
                }else{
                    unblockedbreinsert.Add(s);   
                }
            }

            Push(unblockedbreinsert, bdir);
            progress.Enqueue(new Level(this));
        }

        // FLOOR
        if (tiles.All(t => t.block == 'p' ^ t.floor != 'w')){ // Player win
            GameData.lvlState = LvlState.Won;
        }
        if (tiles.All(t => t.block != 'p' || t.floor == 'h')){  // Losing to a hole
            foreach (Tile t in tiles.Where(t => t.block == 'p')) t.block = '-';
            GameData.lvlState = LvlState.Lost;
        }
        foreach(Tile t in tiles.Where(t => t.block == 's' && t.floor == 'h')){ // Slime falling
            t.block = '-'; t.floor = '-';
        }
        string info = string.Join('\n', tiles.Where(t => t.block == 'p' && t.floor == 'i').Select(t => t.data).Distinct());

        return (progress, info);
    }

    private void Push(HashSet<ValueTuple<Tile, Frac>> reinsert, Vector2Int dir){
        Frac extra = 0;
        HashSet<ValueTuple<Tile, Vector2Int>> squish = new();
        foreach(ValueTuple<Tile, Frac> r in reinsert){
            // Item1 is tile, Item2 is slime needed to add back
            // Add back the player from its advanced edge
            Tile wall = First(r.Item1, dir, "wp"); // Find next wall tile
            if(Count(r.Item1, dir, wall, "-") >= r.Item2){ // Is there enough space to push it?
                var temp = Past(r.Item1, dir, "-", r.Item2);
                Spill(r.Item1, dir, temp, "-", 's'); // If so just push it without squishing.
            }else{ // Otherwise...
                extra += (r.Item2 - Count(r.Item1, dir, wall, "-")) * r.Item1.Dim(dir.Ccw());
                Spill(r.Item1, dir, wall, "-", 's'); // Fill the column entirely with slime
                Tile currtile = r.Item1; // Add to the squish set whatever's extra
                while(currtile != null && currtile != wall){
                    squish.Add((currtile, dir.Ccw()));
                    squish.Add((currtile, dir.Cw()));
                    currtile = currtile.N(dir);
                }
            }
        }
        // Sort the various squishes, least space first
        List<ValueTuple<Tile, Vector2Int>> sortedsquish = squish.OrderBy(s =>
            Count(s.Item1, s.Item2, First(s.Item1, s.Item2, "wp"), "-")).ToList();
        while(sortedsquish.Count() > 0){
            Frac fair = extra / sortedsquish.Select(s => s.Item1.Dim(s.Item2.Ccw()))
                .Aggregate((a, b) => a + b);
            ValueTuple<Tile, Vector2Int> s = sortedsquish[0];
            Frac space = Count(s.Item1, s.Item2, First(s.Item1, s.Item2, "wp"), "-");
            if(space >= fair){
                Spill(s.Item1, s.Item2, Past(s.Item1, s.Item2, "-", fair), "-", 's');
                extra -= fair * s.Item1.Dim(s.Item2.Ccw());
            }else{
                Spill(s.Item1, s.Item2, First(s.Item1, s.Item2, "wp"), "-", 's');
                extra -= space * s.Item1.Dim(s.Item2.Ccw());
            }
            sortedsquish.RemoveAt(0);
        }
    }

    //From a starting tile, move in a specific direction, count length of certain blocks and stop when quota reached
    private Tile Past(Tile start, Vector2Int dir, string count, Frac quota){
        Frac rem = quota;
        Tile currtile = start;
        while(rem > 0){
            if(currtile is null) throw new Exception($"Found null tile before quota met. rem = {rem}, dir = {dir}");
            if(count.IndexOf(currtile.block) != -1) rem -= currtile.Dim(dir);
            currtile = currtile.N(dir);
        }
        if(rem < 0){
            currtile = currtile.N(-dir);
            Split(currtile, dir, currtile.Dim(dir) + rem);
            return currtile.N(dir);
        }
        return currtile;
    }

    // The previous behavior of Past(quota=0) where it would find the first matching block.
    private Tile First(Tile start, Vector2Int dir, string count){
        Tile currtile = start;
        while (currtile is not null){
            if(count.IndexOf(currtile.block) != -1) return currtile;
            currtile = currtile.N(dir);
        }
        throw new Exception("Found null tile before quota met");
    }

    //Count how much of some blocks are between two tiles
    private Frac Count(Tile start, Vector2Int dir, Tile past, string count){
        Tile currtile = start;
        Frac len = 0;
        while(currtile is not null && currtile != past){
            if(count.IndexOf(currtile.block) != -1){
                len += currtile.Dim(dir);
            }
            currtile = currtile.N(dir);
        }
        return len;
    }

    //Change particular blocks in a line into a different block
    private void Spill(Tile start, Vector2Int dir, Tile past, string count, char block){
        Tile currtile = start;
        while(currtile != null && currtile != past){
            if(count.IndexOf(currtile.block) != -1){
                currtile.block = block;
            }
            currtile = currtile.N(dir);
        }
    }

    //Split a row/column into two
    private void Split(Tile tile, Vector2Int dir, Frac len){
        Tile ftile = new(tile.block, tile.floor, tile.data, 0, 0);
        tiles.Add(ftile);

        ftile.SetDim(dir, tile.Dim(dir) - len);
        ftile.SetDim(dir.Ccw(), tile.Dim(dir.Ccw()));
        tile.SetDim(dir, len);
        
        ftile.Link(dir, tile.N(dir));
        tile.Link(dir, ftile);

        Split(tile.N(dir.Ccw()), dir, dir.Cw());
        Split(tile.N(dir.Cw()), dir, dir.Ccw());
    }
    public void Split(Tile tile, Vector2Int dir, Vector2Int copy){
        Tile ftile = new(tile.block, tile.floor, tile.data, 0, 0);
        tiles.Add(ftile);

        ftile.SetDim(dir, tile.N(copy).N(dir).Dim(dir));
        ftile.SetDim(dir.Ccw(), tile.Dim(dir.Ccw()));
        tile.SetDim(dir, tile.N(copy).Dim(dir));

        ftile.Link(dir, tile.N(dir));
        ftile.Link(copy, tile.N(copy).N(dir));
        tile.Link(dir, ftile);

        if(tile.N(-copy) != null){
            Split(tile.N(-copy), dir, copy);
        }
    }
    
    public Frac Length(Vector2Int dim){
        return tiles.Where(t => t.N(dim.Ccw()) == null)
            .Select(t => t.Dim(dim))
            .Aggregate((a, b) => a + b);
    }
}

public class Tile{
    Tile l = null;
    Tile r = null;
    Tile u = null;
    Tile d = null;
    public char block;
    public char floor;
    public string data;
    Frac width;
    Frac height;

    //Create tile
    public Tile(char block, char floor, string data, Frac width, Frac height){
        this.block = block;
        this.floor = floor;
        this.data = data;
        this.width = width;
        this.height = height;
    }

    //Set the length of a tile in a specific direction
    public void SetDim(Vector2Int dir, Frac newdim){
        if(dir.Horiz()) width = newdim;
        else if(dir.Vert()) height = newdim;
        else throw new Exception($"Invalid direction: {dir}");
    }

    //Get the color of a tile
    public Color TileColor(){
        Dictionary<char, Color> blockcolor = new(){
            {'-', Color.clear},
            {'w', Color.gray},
            {'p', Color.magenta},
            {'s', new Color(0, 1, 0, .7f)}
        };
        Dictionary<char, Color> floorcolor = new(){
            {'-', Color.lightGray}, //empty
            {'w', Color.clear}, //Win
            {'h', Color.black}, //Hole
            {'i', Color.clear}, //Info
            {'b', Color.clear}, //Belt
            {'s', Color.clear}, //Switch
        };
        return blockcolor[block] == Color.clear ? floorcolor[floor] : blockcolor[block];
    }

    //Get the tile that is Next to this one in a specific direction
    public Tile N(Vector2Int dir){
        if(this == null){return null;}
        if(dir == Vector2Int.left){
            return l;
        }
        if(dir == Vector2Int.right){
            return r;
        }
        if(dir == Vector2Int.up){
            return u;
        }
        if(dir == Vector2Int.down){
            return d;
        }
        throw new System.Exception("Invalid direction");
    }

    //Set the tile that's Next to this tile in a specific direction
    public void SetN(Vector2Int dir, Tile tile){
        if(this == null){return;}
        if(dir == Vector2Int.left){
            l = tile;
        }
        if(dir == Vector2Int.right){
            r = tile;
        }
        if(dir == Vector2Int.up){
            u = tile;
        }
        if(dir == Vector2Int.down){
            d = tile;
        }
    }

    //SetN both ways from this tile to other tile in certain direction
    public void Link(Vector2Int dir, Tile tile){
        SetN(dir, tile);
        tile.SetN(-dir, this);
    }

    //Find the length of the tile in a specific direction
    public Frac Dim(Vector2Int dir){
        if(dir.Horiz()){
            return width;
        }
        if(dir.Vert()){
            return height;
        }
        throw new Exception("Invalid direction");
    }

    public Frac Area(){
        return width*height;
    }

    public override string ToString(){
        return $"{this.block}{this.floor}{this.data}";
    }

    public Frac x;
    public Frac y;
    public void calcXrecur(){
        x = l is null ? 0 : l.x + l.Dim(Vector2Int.right);
        if (r is not null) r.calcXrecur();
    }
    public void calcYrecur(){
        y = d is null ? 0 : d.y + d.Dim(Vector2Int.up);
        if (u is not null) u.calcYrecur();
    }
    public Vector2 ScreenSize(float scale){
        return new Vector2(width, height) * scale;
    }
    public Vector2 ScreenPos(Vector2 lvlsize, float scale){
        return (new Vector2(x, y) - lvlsize/2) * scale;
    }
}

public struct Frac : IComparable<Frac>{
    readonly long num;
    readonly long den;

    //Make fraction
    public Frac(long num, long den){
        bool isNegative = num < 0 ^ den < 0;
        if(den == 0) throw new DivideByZeroException("Denominator can't be zero.");
        long a = Math.Abs(num);
        long b = Math.Abs(den);
        while(a > 0 && b > 0){
            if(a > b) a %= b;
            else b %= a;
        }
        long factor = a != 0 ? a : b;
        if(factor == 0) throw new DivideByZeroException("HOW");
        this.num = Math.Abs(num) / factor;
        this.den = Math.Abs(den) / factor;
        if(isNegative) this.num = -this.num;
    }

    //parse fraction as a string
    public Frac(string fracstr){
        string[] parts = fracstr.Split('/');
        this = new Frac(long.Parse(parts[0]), parts.Length > 1 ? long.Parse(parts[1]) : 1);
    }
    
    //Arithmetic operations on the fraction
    public static Frac operator+ (Frac f1, Frac f2){
        return new Frac(checked(f1.num * f2.den + f2.num * f1.den), checked(f1.den * f2.den));
    }
    public static Frac operator- (Frac f1, Frac f2){
        return f1 + (-f2);
    }
    public static Frac operator- (Frac f){
        return new Frac(-f.num, f.den);
    }
    public static Frac operator* (Frac f1, Frac f2){
        return new Frac(checked(f1.num * f2.num), checked(f1.den * f2.den));
    }
    public static Frac operator/ (Frac f1, Frac f2){
        return new Frac(checked(f1.num * f2.den), checked(f1.den * f2.num));
    }
    
    public static bool operator> (Frac f1, Frac f2){
        return (f1 - f2).num > 0;
    }
    public static bool operator< (Frac f1, Frac f2){
        return (f1 - f2).num < 0;
    }
    public int CompareTo(Frac other){
        return this == other ? 0 : this > other ? 1 : -1;
    }
    public static implicit operator Frac(long n){
        return new Frac(n, 1);
    }
    public static implicit operator float(Frac f){
        return (float) f.num / f.den;
    }
    public override string ToString(){
        return $"{num}/{den}";
    }
    public string Mixed(){
        if (this < 0) return '-' + (-this).Mixed();
        if (den == 1) return num.ToString();
        if (this < 1) return ToString();
        return $"{num / den} {num%den}/{den}";
    }
}

// FOR NODES

public class LvlNode{
    public string lvlID;
    private Vector2 gridPos;
    public string[] connections;
    public int condition;
    public LvlNode(string id, string nodeX, string nodeY, string nodeConn, string nodeCond){
        lvlID = id;
        gridPos = new Vector2(int.Parse(nodeX), int.Parse(nodeY));
        connections = nodeConn.Split(',', StringSplitOptions.RemoveEmptyEntries);
        condition = nodeCond.Length == 0 ? 1 : int.Parse(nodeCond);
    }

    public bool Completed(){
        return GameData.completed.Contains(lvlID);
    }

    public int OrigCompletion(){
        return connections.Count(n => GameData.completed.Contains(n));
    }

    public Vector2 Position(RectTransform mapCont){
        return new (gridPos.x*75, gridPos.y*(mapCont.rect.height / 7));
    }
}