using System.Collections.Generic;
using UnityEngine;

public class MarioGame : MonoBehaviour
{
    const int W = 56, H = 12;
    static readonly string[] Map = {
        "........................................................",
        "........................................................",
        "........................................................",
        "...............G.G..................G.G.................",
        "..............####.................#####................",
        "..................................................G.....",
        "........P.........E..........E...............E......F...",
        "....###..?G?..#####...###..?G?..###...#####.....#####...",
        "........................................................",
        "........................................................",
        "==========.....==========================...============",
        "==========.....==========================...============"
    };

    static Sprite pixel;
    int[,] grid = new int[W, H]; // 0空 1砖 2问号 3地面
    readonly List<Transform> blocks = new List<Transform>();
    readonly List<Enemy> enemies = new List<Enemy>();
    readonly List<Transform> coins = new List<Transform>();
    Transform player, flag;
    Vector2 vel;
    bool grounded;
    int score, lives = 3, collected;
    float flagX;
    bool playing = true;

    class Enemy { public Transform t; public float dir = -1; public bool alive = true; }

    void OnEnable()
    {
        if (pixel == null)
        {
            var tex = new Texture2D(1, 1) { filterMode = FilterMode.Point };
            tex.SetPixel(0, 0, Color.white); tex.Apply();
            pixel = Sprite.Create(tex, new Rect(0, 0, 1, 1), new Vector2(.5f, .5f), 1);
        }
        if (Camera.main)
        {
            Camera.main.orthographic = true;
            Camera.main.orthographicSize = 6.8f;
            Camera.main.backgroundColor = new Color(.43f, .78f, 1f);
        }
        Build();
    }

    Transform Box(string name, float x, float y, float w, float h, Color col, Transform parent = null)
    {
        var go = new GameObject(name);
        if (parent) { go.transform.SetParent(parent, false); go.transform.localPosition = new Vector3(x, y, 0); }
        else go.transform.position = new Vector3(x, y, 0);
        go.transform.localScale = new Vector3(w, h, 1);
        var sr = go.AddComponent<SpriteRenderer>();
        sr.sprite = pixel; sr.color = col;
        return go.transform;
    }

    void Build()
    {
        foreach (var b in blocks) if (b) Destroy(b.gameObject);
        foreach (var e in enemies) if (e.t) Destroy(e.t.gameObject);
        foreach (var c in coins) if (c) Destroy(c.gameObject);
        if (player) Destroy(player.gameObject);
        if (flag) Destroy(flag.gameObject);
        blocks.Clear(); enemies.Clear(); coins.Clear();
        grid = new int[W, H];
        vel = Vector2.zero; grounded = false; playing = true;

        for (int r = 0; r < H; r++) for (int c = 0; c < W; c++)
        {
            char ch = Map[r][c];
            float x = c + .5f, y = H - r - .5f;
            if (ch == '#' || ch == '?' || ch == '=')
            {
                int type = ch == '#' ? 1 : ch == '?' ? 2 : 3;
                grid[c, r] = type;
                var col = type == 1 ? new Color(.76f, .43f, .2f) :
                          type == 2 ? new Color(.95f, .72f, .16f) : new Color(.78f, .45f, .2f);
                var b = Box("block", x, y, 1, 1, col);
                if (type == 3) Box("grass", x, y + .45f, 1, .1f, new Color(.38f, .78f, .28f), b);
                blocks.Add(b);
            }
            else if (ch == 'G') coins.Add(Box("coin", x, y, .38f, .38f, new Color(1f, .84f, .24f)));
            else if (ch == 'E') enemies.Add(new Enemy { t = Box("enemy", x, y, .72f, .72f, new Color(.56f, .3f, .15f)) });
            else if (ch == 'P')
            {
                player = Box("player", x, y, .62f, .82f, new Color(.9f, .22f, .27f));
                Box("hat", 0, .45f, 1.12f, .28f, new Color(1f, .78f, .2f), player);
                Box("eye", .22f, .1f, .2f, .16f, Color.black, player);
            }
            else if (ch == 'F')
            {
                flagX = x;
                flag = Box("flag", x + .3f, y + 1.6f, .08f, 3.2f, Color.white);
                Box("banner", .3f, 1.1f, .8f, .6f, new Color(.9f, .2f, .25f), flag);
            }
        }
    }

    bool Hit(Vector2 a, Vector2 b, float aw, float ah, float bw = 1, float bh = 1)
    { return Mathf.Abs(a.x - b.x) <= (aw + bw) * .5f && Mathf.Abs(a.y - b.y) <= (ah + bh) * .5f; }

    void Update()
    {
        if (player == null || Camera.main == null) { OnEnable(); return; }
        if (Input.GetKeyDown(KeyCode.R)) { score = 0; lives = 3; collected = 0; Build(); }
        if (playing) MovePlayer();
        Camera.main.transform.position = new Vector3(Mathf.Clamp(player.position.x, 7.5f, W - 7.5f), 6.2f, -10);
    }

    void MovePlayer()
    {
        float dt = Time.deltaTime;
        float move = (Input.GetKey(KeyCode.D) || Input.GetKey(KeyCode.RightArrow) ? 1 : 0)
                   - (Input.GetKey(KeyCode.A) || Input.GetKey(KeyCode.LeftArrow) ? 1 : 0);
        vel.x = Mathf.MoveTowards(vel.x, move * 6f, 30f * dt);
        bool jump = Input.GetKeyDown(KeyCode.Space) || Input.GetKeyDown(KeyCode.W) || Input.GetKeyDown(KeyCode.UpArrow);
        if (jump && grounded) { vel.y = 13.5f; grounded = false; }
        vel.y = Mathf.Max(vel.y - 26f * dt, -16f);

        var p = player.position;
        p.x += vel.x * dt;
        foreach (var b in blocks)
            if (Hit(p, b.position, .62f, .78f)) // 收窄高度，避免把脚下的格子当成墙
            { p.x = b.position.x + (vel.x > 0 ? -.81f : .81f); vel.x = 0; }
        player.position = p;

        float prevBottom = p.y - .41f;
        p.y += vel.y * dt; grounded = false;
        foreach (var b in blocks)
            if (Hit(p, b.position, .62f, .82f))
            {
                if (vel.y < 0) { p.y = b.position.y + .91f; grounded = true; }
                else
                {
                    p.y = b.position.y - .91f;
                    int c = Mathf.RoundToInt(b.position.x - .5f), r = H - Mathf.RoundToInt(b.position.y + .5f);
                    if (grid[c, r] == 2)
                    {
                        grid[c, r] = 1;
                        b.GetComponent<SpriteRenderer>().color = new Color(.76f, .43f, .2f);
                        score += 100; collected++;
                        coins.Add(Box("coin", b.position.x, b.position.y + .8f, .38f, .38f, new Color(1f, .84f, .24f)));
                    }
                }
                vel.y = 0;
            }
        player.position = p;
        if (p.y < -2f) { LoseLife(); return; }

        for (int i = coins.Count - 1; i >= 0; i--)
            if (Hit(p, coins[i].position, .62f, .82f, .38f, .38f))
            { Destroy(coins[i].gameObject); coins.RemoveAt(i); score += 100; collected++; }

        foreach (var e in enemies)
        {
            if (!e.alive) continue;
            var ep = e.t.position; ep.x += e.dir * 1.6f * dt;
            bool wall = false;
            foreach (var b in blocks) if (Hit(ep, b.position, .72f, .6f)) wall = true;
            int c = Mathf.FloorToInt(ep.x + e.dir * .5f);
            int r = H - Mathf.CeilToInt(ep.y - .36f);
            bool edge = c < 0 || c >= W || r < 0 || r >= H || grid[c, r] == 0;
            if (wall || edge) { ep.x -= e.dir * 1.6f * dt; e.dir *= -1; }
            e.t.position = ep;
            if (Hit(p, ep, .62f, .82f, .72f, .72f))
            {
                if (vel.y < 0 && prevBottom >= ep.y + .1f) { e.alive = false; e.t.gameObject.SetActive(false); vel.y = 8.5f; score += 200; }
                else { LoseLife(); return; }
            }
        }
        if (p.x > flagX + .2f) { score += 500; playing = false; }
    }

    void LoseLife()
    {
        lives--;
        if (lives <= 0) { playing = false; return; }
        Build();
    }

    void OnGUI()
    {
        GUI.color = Color.white;
        GUI.Label(new Rect(16, 12, 400, 30), "SCORE " + score + "   COINS " + collected + "   LIVES " + lives);
        GUI.Label(new Rect(16, 36, 500, 24), "A/D 或 ←→ 移动 · 空格/W/↑ 跳 · 踩怪加分 · 到旗子过关 · R 重开");
        if (!playing)
        {
            GUI.color = new Color(0, 0, 0, .6f);
            GUI.DrawTexture(new Rect(0, 0, Screen.width, Screen.height), Texture2D.whiteTexture);
            GUI.color = Color.white;
            string msg = lives <= 0 ? "GAME OVER" : "YOU WIN!";
            GUI.Label(new Rect(0, Screen.height / 2 - 40, Screen.width, 60), msg,
                new GUIStyle(GUI.skin.label) { fontSize = 46, alignment = TextAnchor.MiddleCenter, fontStyle = FontStyle.Bold });
            GUI.Label(new Rect(0, Screen.height / 2 + 30, Screen.width, 30), "得分 " + score + " · 按 R 再来一局",
                new GUIStyle(GUI.skin.label) { alignment = TextAnchor.MiddleCenter, fontSize = 18 });
        }
    }
}
