using System.Collections.Generic;
using UnityEngine;

/// The upper parts of ships that are not liners: freighters, container ships, lake ships, tankers and warships, and guns for any ship.
public partial class ShipMaker
{
    static readonly Color32[] Crates = { ShipPlan.C(158, 52, 40), ShipPlan.C(40, 84, 128), ShipPlan.C(196, 118, 44), ShipPlan.C(60, 112, 84), ShipPlan.C(176, 176, 170), ShipPlan.C(120, 44, 58), ShipPlan.C(214, 176, 72), ShipPlan.C(52, 60, 74) };
    void Quad(Vector3 a, Vector3 b, Vector3 c, Vector3 d) { Grid(1, 1, (i, j) => i == 0 ? (j == 0 ? a : d) : (j == 0 ? b : c), (i, j) => new Vector2(i * (b - a).magnitude, j * (d - a).magnitude)); }

    /// A mast with a lookout, wires to the sides and, for freighters, cargo booms.
    void Mast(float z, float y, float high, int booms, bool nest = false)
    {
        float r = Mathf.Clamp(high * .011f, .16f, .5f); Vector3 a = new Vector3(0, y, z), b = a + Vector3.up * high; Look(Plain, p.mast); Tube(a, Vector3.Lerp(a, b, .7f), r * 1.3f, r, 10, false); Tube(Vector3.Lerp(a, b, .69f), b, r * .7f, r * .3f, 8); Tube(Vector3.Lerp(a, b, .7f) - Vector3.right * high * .12f, Vector3.Lerp(a, b, .7f) + Vector3.right * high * .12f, r * .5f, r * .5f, 6); mastTop.Add(b);
        for (int k = 0; k < booms; k++) { float f = k % 2 == 0 ? 1 : -1, d = k < 2 ? 1 : -1; Vector3 foot = a + new Vector3(d * 1.2f, 1.6f, f * .5f), tip = a + new Vector3(d * 2.6f, high * .56f, f * high * .62f); Look(Plain, p.mast); Tube(foot, tip, r * .7f, r * .45f, 7); Look(Plain, Dark); Wire(Vector3.Lerp(a, b, .68f), tip, .04f); Wire(tip, tip + Vector3.down * high * .3f, .035f); }
        if (booms > 0) { Look(Plain, Grey); for (int d = -1; d <= 1; d += 2) for (int f = -1; f <= 1; f += 2) Box(a + new Vector3(d * 2, .7f, f * 2), new Vector3(1.6f, 1.4f, 1.3f)); }
        Look(Plain, Dark); float w = Mathf.Max(1, Wide(z / H, y) - .4f); for (int d = -1; d <= 1; d += 2) for (int k = -1; k <= 1; k++) Wire(Vector3.Lerp(a, b, .69f), new Vector3(d * w, y, z + k * 2.4f), .04f);
        if (nest) { Look(Plain, p.upper); Vector3 c = Vector3.Lerp(a, b, .5f); Tube(c + Vector3.forward * .5f, c + new Vector3(0, 1.2f, .5f), .8f, .9f, 12, false); }
    }

    /// A block of cabins with the bridge on top and wings out to both sides.
    float Block(float z0, float z1, int floors, float wide, float y, bool wings)
    {
        float curve = Mathf.Min(wide * .35f, (z1 - z0) * .3f); for (int i = 0; i < floors; i++) { float k = i * .9f; House(Outline(z0 + k * .6f, z1 - k, .6f, wide - i * .25f, curve), y, y + Tier, i == 0 ? Ports : Cabins, p.upper, i < 2); y += Tier; if (i == 1) top = y; }
        float zb = z1 - floors * .9f; bridgeZ = zb - 1; bridgeY = y + Tier * .5f; House(Outline(z0 + (z1 - z0) * .35f, zb, 1, wide * .8f, curve * .8f), y, y + Tier, Bridge, p.upper, false);
        if (wings) for (int d = -1; d <= 1; d += 2) { float x0 = wide * .7f, x1 = W - .4f, m = (x0 + x1) * .5f, l = x1 - x0; if (l < 1.5f) continue; Look(Wall, p.upper); Box(new Vector3(d * m, y + .05f, zb - 3), new Vector3(l, .2f, 3), true); Box(new Vector3(d * m, y + .7f, zb - 1.55f), new Vector3(l, 1.2f, .1f), true); Box(new Vector3(d * x1, y + .7f, zb - 3), new Vector3(.1f, 1.2f, 3), true); Look(Plain, White); Tube(new Vector3(d * (x1 - .6f), y - Tier, zb - 3), new Vector3(d * (x1 - .6f), y, zb - 3), .12f, .12f, 6, false); }
        y += Tier; Look(Plain, p.mast); Vector3 q = new Vector3(0, y, (z0 + zb) * .5f + 2); Tube(q, q + Vector3.up * 9, .3f, .16f, 8); Look(Plain, White); Box(q + new Vector3(0, 6.5f, .6f), new Vector3(4.6f, .5f, .5f), true); Box(q + new Vector3(0, 4.6f, .5f), new Vector3(3, .35f, .4f), true); mastTop.Add(q + Vector3.up * 9);
        return y;
    }
    /// The engine house under a funnel that stands behind the cabins.
    void Casing(float wide, float y, int floors) { base_ = y; if (funnelZ.Count == 0) return; float r = p.funnelWide * 2.1f + 2.5f, z = funnelZ[0]; House(Outline(z - r, z + r, 1, wide, 0), y, y + Tier * floors, Wall, p.upper); base_ = y + Tier * floors; }
    void Pair(float x, float z) { for (int d = 1; d >= -1; d -= 2) boatAt.Add(new Vector3(d * x, top + 2.75f, z)); }

    void Cover(float z, float wide, float len, float tall) { float y = DeckY(z / H); Look(Plate, p.hull); Box(new Vector3(0, y + tall * .5f, z), new Vector3(wide, tall, len)); Look(Plain, ShipPlan.C(122, 114, 94)); Box(new Vector3(0, y + tall + .1f, z), new Vector3(wide + .3f, .22f, len + .3f)); Look(Plain, Dark); for (int i = -2; i <= 2; i++) Box(new Vector3(0, y + tall + .25f, z + i * len * .2f), new Vector3(wide, .08f, .14f)); }

    void Cargo()
    {
        float y = p.side; var dice = new System.Random(p.name.Length * 7 + 3);
        if (p.style == 0)                                                                                     // old freighter: house in the middle, holds and booms before and behind it
        {
            float z0 = -.14f * H, z1 = .15f * H; base_ = Block(z0, z1, 2, W * .92f, y, true); base_ = top; Pair(W * .92f - 1.5f, z1 - 12); Pair(W * .92f - 1.5f, z0 + 7);
            float[] fore = { .27f, .43f, .59f }, aft = { -.27f, -.44f, -.60f }; foreach (float u in fore) Cover(u * H, W * 1.05f, H * .11f, 1.1f); foreach (float u in aft) Cover(u * H, W * 1.05f, H * .11f, 1.1f);
            float up = p.length * .17f; Mast(.35f * H, y, up, 4); Mast(.51f * H, y, up, 4, true); Mast(-.355f * H, y, up, 4); Mast(-.52f * H, y, up * .9f, 4); float yp = DeckY(-.84f); House(Outline(-.93f * H, -.76f * H, 1.2f, W * .7f, 1.5f), yp, yp + Tier, Cabins, p.upper);
            Look(Plain, p.upper); for (int d = -1; d <= 1; d += 2) for (int k = -1; k <= 1; k += 2) { Vector3 v0 = new Vector3(d * W * .5f, base_, k * 5.5f); Tube(v0, v0 + Vector3.up * 2.2f, .4f, .4f, 10, false); Tube(v0 + Vector3.up * 2.2f, v0 + new Vector3(0, 2.8f, 1), .42f, .75f, 10, false); }
        }
        else if (p.style == 1)                                                                                // container ship: bridge near the stern, stacks of boxes
        {
            float z0 = p.houseBack * H, z1 = p.houseFront * H; Block(z0, z1, 6, W * .86f, y, true); Casing(W * .5f, y, 5); Pair(W * .86f - 1.2f, (z0 + z1) * .5f);
            for (float z = -.86f * H; z < .84f * H; z += 14.2f)
            {
                if (z + 8 > z0 - p.funnelWide * 4 && z - 8 < z1) continue; float yd = DeckY(z / H) + 1.3f, w = Mathf.Min(Wide((z + 6.5f) / H, y), Wide((z - 6.5f) / H, y)) - .6f; int across = Mathf.FloorToInt(w * 2 / 2.55f), high = z < z0 ? 5 : z > .66f * H ? 3 : z > .45f * H ? 4 : 5; high = Mathf.Min(high, Mathf.Max(2, Mathf.FloorToInt(p.beam / 6))); if (across < 3) continue; Look(Plate, p.hull); Box(new Vector3(0, yd - .7f, z), new Vector3(across * 2.55f, 1.4f, 12.8f)); Look(Plain, Grey); for (int d = -1; d <= 1; d += 2) Box(new Vector3(d * (across * 1.275f + .1f), yd + 2.6f, z - 7), new Vector3(.4f, 6.5f, .5f));
                for (int i = 0; i < across; i++) { int n = high - dice.Next(4) / 3 * (1 + dice.Next(2)) - (i == 0 || i == across - 1 ? dice.Next(2) : 0); for (int k = 0; k < n; k++) { Look(Pipe, Crates[dice.Next(Crates.Length)]); bool two = dice.Next(4) == 0; Vector3 c = new Vector3((i - (across - 1) * .5f) * 2.55f, yd + (k + .5f) * 2.62f, z); if (!two) Box(c, new Vector3(2.44f, 2.56f, 12.2f)); else { Box(c + Vector3.forward * 3.1f, new Vector3(2.44f, 2.56f, 6)); Look(Pipe, Crates[dice.Next(Crates.Length)]); Box(c - Vector3.forward * 3.1f, new Vector3(2.44f, 2.56f, 6)); } } }
            }
            Mast(.90f * H, DeckY(.90f), 13, 0);
        }
        else                                                                                                  // lake ship: pilot house at the bow, engines at the stern, a row of hatches between
        {
            float yb = DeckY(.86f), z1 = .915f * H; House(Outline(z1 - 17, z1, .8f, W * .8f, 3), yb, yb + Tier, Cabins, p.upper); House(Outline(z1 - 14, z1 - 2, 1, W * .62f, 3), yb + Tier, yb + Tier * 2, Cabins, p.upper); House(Outline(z1 - 11, z1 - 3.5f, 1, W * .42f, 2.6f), yb + Tier * 2, yb + Tier * 3, Bridge, p.upper, false); bridgeZ = z1 - 6; bridgeY = yb + Tier * 2.5f; Mast(z1 - 13, yb + Tier * 2, 11, 0);
            float ya = DeckY(-.86f), z0 = -.955f * H; House(Outline(z0, z0 + 27, .8f, W * .84f, 1), ya, ya + Tier, Ports, p.upper); House(Outline(z0 + 4, z0 + 24, 1, W * .66f, 1), ya + Tier, ya + Tier * 2, Cabins, p.upper); top = ya + Tier; base_ = ya + Tier * 2; Pair(W * .84f - 1.4f, z0 + 14); Mast(z0 + 23, ya + Tier * 2, 14, 0);
            for (float z = -.70f * H; z < .70f * H; z += 7.4f) Cover(z, W * 1.12f, 3.7f, .8f); Look(Plain, ShipPlan.C(214, 150, 40)); for (int d = -1; d <= 1; d += 2) { Box(new Vector3(d * W * .7f, y + 2.6f, 6), new Vector3(.7f, 5.2f, 3)); Box(new Vector3(d * W * .7f, y + .05f, 0), new Vector3(.16f, .12f, H * 1.4f)); } Box(new Vector3(0, y + 5.1f, 6), new Vector3(W * 1.5f, .8f, 1.6f), true);       // the crane that lifts the hatches
        }
    }

    void Tanker()
    {
        float y = p.side, s = Mathf.Clamp(p.beam / 40, .7f, 1.6f), z0 = p.houseBack * H, z1 = p.houseFront * H; Block(z0, z1, 5, W * .74f, y, true); Casing(W * .4f, y, 4); Pair(W * .74f - 1.4f, (z0 + z1) * .5f); Color32 pipe = ShipPlan.C(196, 190, 176);
        float a = z1 + 8, b = .80f * H; for (int k = 0; k < 5; k++) { Look(Pipe, k == 2 ? ShipPlan.C(168, 60, 44) : pipe); float x = (k - 2) * 1.5f * s; Tube(new Vector3(x, y + 1.3f, a), new Vector3(x, y + 1.3f, b), .42f * s, .42f * s, 8); } Look(Plain, Grey); for (float z = a; z < b; z += 9) Box(new Vector3(0, y + .5f, z), new Vector3(8 * s, .9f, .5f));
        Look(Plain, White); Box(new Vector3(-6 * s, y + 3.1f, (a + b) * .5f), new Vector3(1.6f, .16f, b - a), true); for (int d = -1; d <= 1; d += 2) { float x = -6 * s + d * .8f; Look(Rail, White); Grid(1, 1, (i, j) => new Vector3(x, y + 3.15f + j * 1.1f, i == 0 ? a : b), (i, j) => new Vector2(i * (b - a), j)); Look(Plain, White); for (float z = a; z < b; z += 12) Box(new Vector3(x, y + 1.5f, z), new Vector3(.16f, 3.1f, .16f)); }       // the raised walkway
        float m = (a + b) * .5f; for (int k = -3; k <= 3; k++) { Look(Pipe, pipe); Tube(new Vector3(-W * .82f, y + 1.7f, m + k * 2.6f), new Vector3(W * .82f, y + 1.7f, m + k * 2.6f), .36f * s, .36f * s, 8); Look(Plain, Dark); for (int d = -1; d <= 1; d += 2) Tube(new Vector3(d * W * .82f, y + 1.7f, m + k * 2.6f), new Vector3(d * (W * .82f + .5f), y + 1.7f, m + k * 2.6f), .62f * s, .62f * s, 10); }       // where the hoses go
        for (int d = -1; d <= 1; d += 2) { Vector3 q = new Vector3(d * W * .5f, y, m + 13); Look(Plain, White); Tube(q, q + Vector3.up * 9 * s, .9f * s, .7f * s, 10); Tube(q + Vector3.up * 8.6f * s, q + new Vector3(0, 10.5f * s, 18 * s), .5f * s, .3f * s, 8); Look(Plain, Dark); Wire(q + Vector3.up * 9.6f * s, q + new Vector3(0, 10.5f * s, 18 * s), .06f); }
        for (float z = a + 8; z < b; z += 24 * s) for (int d = -1; d <= 1; d += 2) { Look(Plain, pipe); Tube(new Vector3(d * W * .56f, y, z), new Vector3(d * W * .56f, y + 1.1f, z), 1.1f, 1.1f, 12); Tube(new Vector3(d * W * .72f, y, z + 7), new Vector3(d * W * .72f, y + 2.6f, z + 7), .28f, .28f, 8); }
        Mast(.88f * H, DeckY(.88f), 15 * s, 0);
    }

    // ---- guns
    /// A big gun turret. dir: 1 looks ahead, -1 looks back.
    void Turret(Vector3 at, float s, int barrels, float dir, float lift)
    {
        if (loose && !apart) { guns.Add(new Gun { at = at, dir = dir, barrels = barrels, wide = Mathf.Min(2.7f, 7.6f / Mathf.Max(1, barrels)) * s, pivot = lift + .5f, mouth = new Vector3(0, 2.7f * s, 19.7f * s * dir), body = Aside("Turret", () => Turret(Vector3.zero, s, barrels, dir, lift)) }); return; }
        Look(Wall, p.upper); Tube(at, at + Vector3.up * (lift + .5f), 5.0f * s, 5.0f * s, 24, true); Vector3 o = at + Vector3.up * (lift + .5f); var foot = new[] { new Vector2(-4.4f, -7.4f), new Vector2(4.4f, -7.4f), new Vector2(5.7f, -2.2f), new Vector2(4.6f, 5.4f), new Vector2(-4.6f, 5.4f), new Vector2(-5.7f, -2.2f) }; System.Func<int, float, Vector3> q = (i, up) => { var f = foot[i % 6]; float k = up > 0 ? .86f : 1; return o + new Vector3(f.x * k * s * dir, up * 3.3f * s, (f.y * k - (up > 0 && f.y > 0 ? 1.4f : 0)) * s * dir); };
        for (int i = 0; i < 6; i++) Quad(q(i, 0), q(i + 1, 0), q(i + 1, 1), q(i, 1)); Quad(q(0, 1), q(1, 1), q(2, 1), q(5, 1)); Quad(q(5, 1), q(2, 1), q(3, 1), q(4, 1));
        float gap = Mathf.Min(2.7f, 7.6f / Mathf.Max(1, barrels)); for (int b = 0; b < barrels; b++) { float x = (b - (barrels - 1) * .5f) * gap * s; Vector3 g = o + new Vector3(x, 1.7f * s, 4.2f * s * dir), e = g + new Vector3(0, 1.0f * s, 15.5f * s * dir); Look(Plain, ShipPlan.C(60, 62, 62)); Tube(g, Vector3.Lerp(g, e, .12f), .95f * s, .72f * s, 10); Look(Plain, p.upper); Tube(g, e, .60f * s, .40f * s, 12); Look(Plain, Dark); Tube(e - (e - g).normalized * .05f, e + (e - g).normalized * .03f, .30f * s, .30f * s, 10); }
        Look(Plain, p.upper); for (int d = -1; d <= 1; d += 2) Box(o + new Vector3(d * 5.4f * s, 2.5f * s, -3.2f * s * dir), new Vector3(1.6f, 1, 1.3f) * s, true);
    }
    void Finder(Vector3 at, float s) { Look(Wall, p.upper); Tube(at, at + Vector3.up * 2.2f * s, 1.9f * s, 1.7f * s, 14); Tube(at + new Vector3(-5 * s, 1.5f * s, .8f * s), at + new Vector3(5 * s, 1.5f * s, .8f * s), .55f * s, .55f * s, 10); Look(Shiny, ShipPlan.C(30, 40, 48)); for (int d = -1; d <= 1; d += 2) Box(at + new Vector3(d * 4.6f * s, 1.5f * s, 1.45f * s), new Vector3(.6f, .5f, .2f) * s); }

    void Warship()
    {
        float s = p.length / 255, y = p.side - .1f, g = Mathf.Clamp(p.gunSize, .2f, 1.4f), step = 20.5f * g, lift = 4.6f * g; float zf = .60f * H, za = -.62f * H;
        for (int i = 0; i < p.fore; i++) { float z = zf - (i % 2) * step - (i / 2) * step * 2.1f, up = i % 2 == 1 ? lift : 0; Turret(new Vector3(0, DeckY(z / H) - .2f, z), g, p.barrels, 1, up); }
        for (int i = 0; i < p.aft; i++) { float z = za + (i % 2) * step + (i / 2) * step * 2.1f, up = i % 2 == 1 ? lift : 0; Turret(new Vector3(0, DeckY(z / H) - .2f, z), g, p.barrels, -1, up); }
        float front = zf - (Mathf.Max(1, p.fore) - 1) * step - 10 * g, back = za + (Mathf.Max(1, p.aft) - 1) * step + 10 * g, w1 = W * .70f, w2 = W * .48f; House(Outline(back, front, W * .2f, w1, w1 * .5f), y, y + Tier, Wall, p.upper); House(Outline(back + 7 * s, front - 6 * s, W * .3f, w2, w2 * .6f), y + Tier, y + Tier * 2, Cabins, p.upper); top = y + Tier; float y2 = y + Tier * 2;
        float zt = front - 13 * s, w = Mathf.Max(2, W * .34f); int floors = Mathf.RoundToInt(2 + p.tower * s); base_ = y2;                                                    // the tower with the bridge
        for (int i = 0; i < floors; i++) { float k = i < 2 ? 1.15f - i * .2f : .66f - (i - 2) * .22f / floors; bool eye = i == Mathf.Min(1, floors - 1) || i == floors - 1; House(Outline(zt - 11 * s * k, zt + 8 * s * k, 0, w * k, w * k * .7f), y2 + i * Tier, y2 + (i + 1) * Tier, eye ? Bridge : Wall, p.upper, false, eye ? .3f : .08f, i < 2 || i == floors - 1); if (i == 1 || i == floors / 2 + 1) for (int d = -1; d <= 1; d += 2) { Look(Wall, p.upper); Box(new Vector3(d * w * (k + .25f), y2 + i * Tier + .4f, zt), new Vector3(w * .6f, .9f, 4 * s), true); } }
        float yt = y2 + floors * Tier; bridgeZ = zt + 4 * s; bridgeY = y2 + Tier * 1.5f; Finder(new Vector3(0, yt, zt), Mathf.Max(.45f, s * .95f)); Mast(zt - 13 * s, y2, (yt - y2) + 17 * s, 0); Look(Plain, Grey); Vector3 ra = new Vector3(0, yt + 6 * s, zt - 12 * s); for (int i = 0; i < 4; i++) { Box(ra + new Vector3(0, i * .8f * s, 0), new Vector3(5 * s, .14f, .14f), true); } for (int i = -2; i <= 2; i++) Box(ra + new Vector3(i * 1.2f * s, 1.2f * s, 0), new Vector3(.14f, 2.8f * s, .14f), true);
        float zr = back + 15 * s; for (int i = 0; i < Mathf.Max(1, floors / 2); i++) House(Outline(zr - 7 * s, zr + 7 * s, 0, w * (.9f - i * .15f), w * .4f), y2 + i * Tier, y2 + (i + 1) * Tier, Wall, p.upper, false); Finder(new Vector3(0, y2 + Mathf.Max(1, floors / 2) * Tier, zr), Mathf.Max(.4f, s * .8f)); Mast(zr + 10 * s, y2, (yt - y2) * .8f + 10 * s, 0);
        for (int i = 0; i < p.side_; i++) for (int d = -1; d <= 1; d += 2) { float z = Mathf.Lerp(front - 14 * s, back + 14 * s, p.side_ == 1 ? .5f : i / (p.side_ - 1f)); float k = g * .40f; Vector3 at = new Vector3(d * W * .82f, y, z); Look(Wall, p.upper); Tube(at, at + Vector3.up * 1.2f, 2.5f * k * 1.8f, 2.3f * k * 1.8f, 16); Box(at + Vector3.up * (1.2f + 1.3f * k), new Vector3(7.5f * k, 2.9f * k, 7 * k)); for (int b = -1; b <= 1; b += 2) { Look(Plain, p.upper); Vector3 m = at + new Vector3(d * 3.4f * k, 1.4f + 1.4f * k, b * 1.2f * k); Tube(m, m + new Vector3(d * 11 * k, 3 * k, 0), .34f * k, .24f * k, 8); } }
        for (int i = 0; i < 6; i++) for (int d = -1; d <= 1; d += 2) { float z = Mathf.Lerp(front - 20 * s, back + 20 * s, i / 5f); Vector3 at = new Vector3(d * (w2 - 1.3f), y2, z); Look(Plain, Dark); Tube(at, at + Vector3.up, .5f, .3f, 8); for (int b = -1; b <= 1; b += 2) Wire(at + new Vector3(0, 1.1f, b * .25f), at + new Vector3(d * 1.7f, 2.9f, b * .25f), .09f); }       // small guns against planes
        for (int i = 0; i < funnelZ.Count; i++) { House(Outline(funnelZ[i] - 9 * s, funnelZ[i] + 9 * s, 0, w2 * .62f, 2 * s), y2, y2 + Tier, Wall, p.upper, false); for (int d = -1; d <= 1; d += 2) { Look(Shiny, ShipPlan.C(190, 200, 204)); Vector3 l = new Vector3(d * w2 * .55f, y2 + Tier + 1.2f, funnelZ[i] + 6 * s); Tube(l, l + new Vector3(d * .5f, 0, 1.2f * s), .9f * s, .9f * s, 14); } }       // searchlights
        if (s > .7f) { float zc = funnelZ.Count > 0 ? funnelZ[funnelZ.Count - 1] - 16 * s : 0; Look(Plain, Dark); Box(new Vector3(0, y2 + .8f, zc), new Vector3(w2 * 1.7f, .7f, 2)); Look(Plain, p.upper); for (int d = -1; d <= 1; d += 2) { Vector3 q = new Vector3(d * w2 * .6f, y2, zc + 5); Tube(q, q + Vector3.up * 7 * s, .7f * s, .5f * s, 10); Tube(q + Vector3.up * 6.5f * s, q + new Vector3(d * 3, 9 * s, -11 * s), .4f * s, .25f * s, 8); } }
        int row = Mathf.Max(1, p.boats / 2); for (int i = 0; i < row; i++) Pair(w1 - 1.1f, Mathf.Lerp((front + back) * .5f + row * 5.2f, (front + back) * .5f - row * 5.2f, (i + .5f) / row));
        if (p.rails) for (int d = -1; d <= 1; d += 2) for (int k = -1; k <= 1; k++) { Look(Plain, Dark); Tube(new Vector3(k * .8f, y2 + 1, -.02f * H - 3.5f), new Vector3(k * .8f, y2 + 1, -.02f * H + 3.5f), .38f, .38f, 8); }       // torpedo tubes
    }
    /// Guns on a liner that went to war.
    void Armed()
    {
        if (p.laser)                                                                                         // a fat gold cannon with a wide black mouth, on a turning mount
        {
            float u = p.houseFront + .24f; Cannon(new Vector3(0, DeckY(u), u * H), p.beam / 32);
        }
        float g = Mathf.Clamp(p.gunSize, .2f, 2.4f); for (int i = 0; i < p.fore; i++) { float z = (p.houseFront + .10f + i * .085f) * H; if (z > p.foredeck * H + 200) break; Turret(new Vector3(0, DeckY(z / H), z), g, p.barrels, 1, (p.fore - 1 - i) * 3.2f * g); } for (int i = 0; i < p.aft; i++) { float z = (p.houseBack - .10f - i * .085f) * H; Turret(new Vector3(0, DeckY(z / H), z), g, p.barrels, -1, (p.aft - 1 - i) * 3.2f * g); }
    }
}
