using System.Numerics;
using Raylib_cs;

namespace CakeWars;

public static class UIRenderer
{
    public static void DrawCake(GameState state)
    {
        int tier = state.CakeTier;

        float cakeW = 220f;
        float cakeH = 110f;
        float cakeX = 15f;

        // Layer 1: Bottom
        DrawCakeLayer(state.LayerFlavors[0], "bottom", tier, new Rectangle(cakeX, GameConfig.GroundY - cakeH, cakeW, cakeH), new Color(240, 190, 130, 255));

        // Layer 2: Middle (spaced cleanly above Layer 1)
        if (state.CakeLayersUnlocked >= 2)
        {
            float layer2Y = GameConfig.GroundY - cakeH - 102f;
            DrawCakeLayer(state.LayerFlavors[1], "middle", tier, new Rectangle(cakeX, layer2Y, cakeW, cakeH), new Color(245, 205, 145, 255));
        }

        // Layer 3: Top (spaced cleanly above Layer 2)
        if (state.CakeLayersUnlocked >= 3)
        {
            float layer3Y = GameConfig.GroundY - cakeH - 102f - 92f;
            DrawCakeLayer(state.LayerFlavors[2], "top", tier, new Rectangle(cakeX, layer3Y, cakeW, cakeH), new Color(250, 215, 160, 255));
        }

        // Turrets on their respective layer slots
        for (int i = 0; i < 3; i++)
        {
            var slot = state.CakeTurrets[i];
            Vector2 pos = new Vector2(20, GameConfig.GroundY) + slot.RelativeOffset;

            if (slot.Unlocked)
            {
                if (slot.HasTurret)
                {
                    if (AssetManager.TurretTextures.TryGetValue(slot.Type, out Texture2D turretTex))
                    {
                        float turretDrawSize = 95f;
                        float rad = slot.CurrentAngle * (MathF.PI / 180f);
                        Vector2 recoilShift = new Vector2(MathF.Cos(rad), MathF.Sin(rad)) * -slot.RecoilOffset;

                        Rectangle source = new Rectangle(0, 0, turretTex.Width, turretTex.Height);
                        Rectangle dest = new Rectangle(
                            pos.X + 10f + recoilShift.X,
                            pos.Y + 10f + recoilShift.Y,
                            turretDrawSize,
                            turretDrawSize
                        );
                        Vector2 origin = new Vector2(turretDrawSize / 2f, turretDrawSize / 2f);

                        Raylib.DrawTexturePro(turretTex, source, dest, origin, slot.CurrentAngle, Color.White);
                    }
                    else
                    {
                        Color boxCol = slot.IsFlamethrower ? Color.Orange : Color.Magenta;
                        Raylib.DrawRectangle((int)pos.X, (int)pos.Y, 20, 20, boxCol);
                        AssetManager.DrawGameText("T", (int)pos.X + 5, (int)pos.Y + 2, 14, Color.White);
                    }
                }
                else
                {
                    if (AssetManager.HasTurretPlaceholder)
                    {
                        float ringSize = 48f;
                        float spinAngle = (float)Raylib.GetTime() * 25f; // Gentle slow rotation
                        Rectangle source = new Rectangle(0, 0, AssetManager.TurretPlaceholderTex.Width, AssetManager.TurretPlaceholderTex.Height);
                        Rectangle dest = new Rectangle(pos.X + 10f, pos.Y + 10f, ringSize, ringSize);
                        Vector2 origin = new Vector2(ringSize / 2f, ringSize / 2f);

                        Raylib.DrawTexturePro(AssetManager.TurretPlaceholderTex, source, dest, origin, spinAngle, Color.White);
                    }
                    else
                    {
                        Raylib.DrawRectangleLines((int)pos.X, (int)pos.Y, 20, 20, Color.DarkGray);
                    }
                }
            }
        }
    }

    private static void DrawCakeLayer(string flavor, string position, int tier, Rectangle destRect, Color fallbackColor)
    {
        string key = $"{flavor}_{position}_{tier}";

        if (AssetManager.CakeTextures.TryGetValue(key, out Texture2D tex))
        {
            Rectangle source = new Rectangle(0, 0, tex.Width, tex.Height);
            Raylib.DrawTexturePro(tex, source, destRect, Vector2.Zero, 0f, Color.White);
        }
        else
        {
            // Fallback rectangle if texture isn't found
            Raylib.DrawRectangleRec(destRect, fallbackColor);
            Raylib.DrawRectangleLinesEx(destRect, 1, Color.DarkBrown);
        }
    }

    public static void DrawTopHUD(GameState state)
    {
        Raylib.DrawRectangle(0, 0, GameConfig.ScreenWidth, 60, new Color(0, 0, 0, 180));

        AssetManager.DrawGameText($"Crumbs: {(int)state.Crumbs}", 20, 18, 22, Color.Gold);
        AssetManager.DrawGameText($"Cake HP: {(int)state.CakeHp}/{state.MaxCakeHp}", 210, 18, 20, Color.RayWhite);
        AssetManager.DrawGameText($"Window Sealed: {state.WindowSealed:F1}%", 460, 18, 20, Color.SkyBlue);

        string tierName = state.CakeTier == 1 ? "Plain Sponge" : (state.CakeTier == 2 ? "Frosted" : "Frosted + Iced");
        AssetManager.DrawGameText($"Cake: {tierName}", 740, 12, 16, Color.Yellow);

        if (state.CakeTier < 3)
        {
            float targetExp = state.ExpMilestones[state.CakeTier];
            float expPct = Math.Clamp(state.CakeExp / targetExp, 0f, 1f);
            Raylib.DrawRectangle(740, 32, 160, 10, Color.DarkGray);
            Raylib.DrawRectangle(740, 32, (int)(160 * expPct), 10, Color.Orange);
            AssetManager.DrawGameText($"EXP: {(int)state.CakeExp}/{(int)targetExp}", 910, 30, 12, Color.RayWhite);
        }
        else
        {
            AssetManager.DrawGameText("MAX TIER", 740, 32, 12, Color.Green);
        }

        Rectangle ultimateBtn = new Rectangle(1030, 10, 230, 40);
        Vector2 m = Raylib.GetMousePosition();
        bool hovered = Raylib.CheckCollisionPointRec(m, ultimateBtn);

        Color btnColor = state.UltimateTimer <= 0
            ? (state.UltimateTargetingActive ? Color.Red : (hovered ? Color.DarkGreen : Color.Green))
            : Color.DarkGray;

        Raylib.DrawRectangleRec(ultimateBtn, btnColor);
        Raylib.DrawRectangleLinesEx(ultimateBtn, 1, Color.White);

        string abilityName = state.CakeTier == 1 ? "BUG SWATTER" : (state.CakeTier == 2 ? "BUG SPRAY" : "DAMP CLOTH");
        string ultimateLabel = state.UltimateTimer <= 0
            ? (state.UltimateTargetingActive ? (state.CakeTier == 3 ? "WIPING TABLE..." : "CLICK TO DEPLOY") : $"[READY] {abilityName}")
            : $"{abilityName}: {state.UltimateTimer:F1}s";

        AssetManager.DrawGameText(ultimateLabel, (int)ultimateBtn.X + 10, (int)ultimateBtn.Y + 12, 13, Color.White);

        int questY = 70;
        foreach (var q in state.ActiveQuests)
        {
            Color qColor = q.Completed ? Color.Green : Color.Yellow;
            string status = q.Completed ? "ACTIVE" : $"{q.CurrentCount}/{q.TargetCount}";
            AssetManager.DrawGameText($"Flavor: {q.Name} ({status}) - {q.BuffDescription}", GameConfig.ScreenWidth - 450, questY, 14, qColor);
            questY += 20;
        }
    }

    public static void DrawBottomControlPanel(GameState state)
    {
        Raylib.DrawRectangle(0, 590, GameConfig.ScreenWidth, 130, new Color(20, 20, 25, 235));
        Raylib.DrawLine(0, 590, GameConfig.ScreenWidth, 590, Color.Gold);

        Vector2 m = Raylib.GetMousePosition();

        DrawTabButton("RECIPES", BottomTab.Recipes, state.ActiveTab, new Rectangle(20, 600, 140, 36), m);
        DrawTabButton("CAKE", BottomTab.Cake, state.ActiveTab, new Rectangle(170, 600, 140, 36), m);
        DrawTabButton("TOPPINGS", BottomTab.Toppings, state.ActiveTab, new Rectangle(320, 600, 140, 36), m);

        if (state.OvenQueue.Count > 0)
        {
            var top = state.OvenQueue.Peek();
            float pct = Math.Clamp(1f - (top.BakeTimeRemaining / top.BakeTimeTotal), 0f, 1f);
            AssetManager.DrawGameText($"Oven: {top.Name} ({state.OvenQueue.Count} queued)", 500, 608, 15, Color.Orange);
            Raylib.DrawRectangle(730, 611, 120, 12, Color.DarkGray);
            Raylib.DrawRectangle(730, 611, (int)(120 * pct), 12, Color.Gold);
        }
        else
        {
            AssetManager.DrawGameText("Oven: Idle", 500, 608, 15, Color.Gray);
        }

        if (state.ActiveTab == BottomTab.Recipes)
        {
            int gCost = state.CakeTier == 1 ? 25 : (state.CakeTier == 2 ? 45 : 75);
            string gName = state.CakeTier == 1 ? "Long Dough" : (state.CakeTier == 2 ? "Long Bread" : "Eclair");
            float gTime = state.CakeTier == 1 ? 2.0f : (state.CakeTier == 2 ? 3.0f : 4.5f);
            DrawActionButton(new Rectangle(20, 646, 170, 60), gName, $"{gCost}c | {gTime:F1}s", state.Crumbs >= gCost && state.OvenQueue.Count < 4, m);

            int rCost = GameConfig.RangedUnitCost(state.CakeTier);
            string rName = state.CakeTier == 1 ? "Cookie Dough" : (state.CakeTier == 2 ? "Baked Cookie" : "Choco Cookie");
            float rTime = state.CakeTier == 1 ? 3.5f : (state.CakeTier == 2 ? 4.0f : 5.0f);
            DrawActionButton(new Rectangle(200, 646, 170, 60), rName, $"{rCost}c | {rTime:F1}s", state.Crumbs >= rCost && state.OvenQueue.Count < 4, m);

            int mCost = state.CakeTier == 1 ? 90 : (state.CakeTier == 2 ? 140 : 210);
            string mName = state.CakeTier == 1 ? "Wet Flour" : (state.CakeTier == 2 ? "Naked Cupcake" : "Frosted Cupcake");
            float mTime = state.CakeTier == 1 ? 6.0f : (state.CakeTier == 2 ? 7.5f : 9.0f);
            DrawActionButton(new Rectangle(380, 646, 170, 60), mName, $"{mCost}c | {mTime:F1}s", state.Crumbs >= mCost && state.OvenQueue.Count < 4, m);

            int fCost = state.CakeTier == 1 ? 80 : (state.CakeTier == 2 ? 110 : 150);
            string fName = state.CakeTier == 1 ? "Flour Puff" : (state.CakeTier == 2 ? "Powder Sugar" : "Cocoa Powder");
            float fTime = state.CakeTier == 1 ? 4.0f : (state.CakeTier == 2 ? 4.5f : 5.5f);
            DrawActionButton(new Rectangle(560, 646, 170, 60), fName, $"{fCost}c | {fTime:F1}s", state.Crumbs >= fCost && state.OvenQueue.Count < 4, m);
        }
        else if (state.ActiveTab == BottomTab.Cake)
        {
            int layerCost = GameConfig.LayerCost(state.CakeLayersUnlocked);
            Rectangle layerBtn = new Rectangle(20, 646, 260, 60);

            if (state.CakeLayersUnlocked < 3)
            {
                DrawActionButton(layerBtn, $"Upgrade Layer {state.CakeLayersUnlocked + 1}", $"Cost: {layerCost} Crumbs", state.Crumbs >= layerCost, m);
            }
            else
            {
                DrawLockedButton(layerBtn, "MAX LAYERS (3/3)");
            }

            AssetManager.DrawGameText($"Current Cake Layers: {state.CakeLayersUnlocked}/3", 310, 655, 16, Color.Gold);
            AssetManager.DrawGameText("Each layer allows mounting 1 additional Turret.", 310, 678, 14, Color.LightGray);
        }
        else if (state.ActiveTab == BottomTab.Toppings)
        {
            for (int i = 0; i < 3; i++)
            {
                var slot = state.CakeTurrets[i];
                if (!slot.Unlocked)
                {
                    DrawLockedButton(new Rectangle(20 + (i * 400), 646, 385, 56), $"Layer {i + 1} Slot: Locked (Upgrade Cake First)");
                }
                else if (slot.HasTurret)
                {
                    if (slot.Tier < state.CakeTier)
                    {
                        int nextTier = slot.Tier + 1;
                        int upgradeCost = nextTier == 2 ? 60 : 80;
                        DrawActionButton(
                            new Rectangle(20 + (i * 400), 646, 385, 56),
                            $"Upgrade {slot.Name} -> Tier {nextTier}",
                            $"Cost: {upgradeCost}c",
                            state.Crumbs >= upgradeCost,
                            m
                        );
                    }
                    else if (slot.Tier == 3)
                    {
                        DrawLockedButton(new Rectangle(20 + (i * 400), 646, 385, 56), $"Layer {i + 1}: {slot.Name} [MAX TIER 3]");
                    }
                    else
                    {
                        DrawLockedButton(new Rectangle(20 + (i * 400), 646, 385, 56), $"Layer {i + 1}: {slot.Name} (Evolve Cake to Upgrade)");
                    }
                }
                else
                {
                    int rapidCost = state.CakeTier == 1 ? 60 : (state.CakeTier == 2 ? 110 : 180);
                    string rapidName = state.CakeTier == 1 ? "Sprinkles" : (state.CakeTier == 2 ? "Choco Chip" : "Cherry");

                    int aoeCost = state.CakeTier == 1 ? 80 : (state.CakeTier == 2 ? 130 : 200);
                    string aoeName = state.CakeTier == 1 ? "Popping Candy" : (state.CakeTier == 2 ? "Marshmallow" : "Whipped Cream");

                    int flameCost = state.CakeTier == 1 ? 70 : (state.CakeTier == 2 ? 120 : 190);
                    string flameName = state.CakeTier == 1 ? "B-Day Candle" : (state.CakeTier == 2 ? "Firework" : "Creme Brulee");

                    DrawActionButton(new Rectangle(20 + (i * 400), 646, 125, 56), rapidName, $"{rapidCost}c", state.Crumbs >= rapidCost, m);
                    DrawActionButton(new Rectangle(150 + (i * 400), 646, 125, 56), aoeName, $"{aoeCost}c (AOE)", state.Crumbs >= aoeCost, m);
                    DrawActionButton(new Rectangle(280 + (i * 400), 646, 125, 56), flameName, $"{flameCost}c (Melt)", state.Crumbs >= flameCost, m);
                }
            }
        }
    }

    private static void DrawTabButton(string label, BottomTab tab, BottomTab activeTab, Rectangle rect, Vector2 mousePos)
    {
        bool isActive = (activeTab == tab);
        bool hovered = Raylib.CheckCollisionPointRec(mousePos, rect);

        Color col = isActive ? new Color(210, 160, 80, 255) : (hovered ? Color.DarkGray : new Color(50, 50, 60, 255));
        Raylib.DrawRectangleRec(rect, col);
        Raylib.DrawRectangleLinesEx(rect, 1, isActive ? Color.Gold : Color.Gray);

        AssetManager.DrawGameText(label, (int)rect.X + 25, (int)rect.Y + 10, 16, isActive ? Color.Black : Color.White);
    }

    private static void DrawActionButton(Rectangle rect, string title, string subtext, bool canAfford, Vector2 mousePos)
    {
        bool hovered = Raylib.CheckCollisionPointRec(mousePos, rect);
        Color col = canAfford ? (hovered ? new Color(90, 130, 90, 255) : new Color(55, 85, 55, 255)) : new Color(60, 60, 65, 255);

        Raylib.DrawRectangleRec(rect, col);
        Raylib.DrawRectangleLinesEx(rect, 1, canAfford ? Color.Green : Color.DarkGray);

        AssetManager.DrawGameText(title, (int)rect.X + 8, (int)rect.Y + 10, 14, canAfford ? Color.White : Color.Gray);
        AssetManager.DrawGameText(subtext, (int)rect.X + 8, (int)rect.Y + 32, 12, canAfford ? Color.Gold : Color.DarkGray);
    }

    private static void DrawLockedButton(Rectangle rect, string title)
    {
        Raylib.DrawRectangleRec(rect, new Color(40, 40, 45, 255));
        Raylib.DrawRectangleLinesEx(rect, 1, Color.DarkGray);
        AssetManager.DrawGameText(title, (int)rect.X + 10, (int)rect.Y + 20, 13, Color.Gray);
    }

    public static void DrawFlavorSelectionModal(GameState state)
    {
        // Dim the gameplay behind the modal
        Raylib.DrawRectangle(0, 0, GameConfig.ScreenWidth, GameConfig.ScreenHeight, new Color(0, 0, 0, 175));

        // 1. Draw Wooden Cabinet Background (1354x696 scaled proportionally to 1120x576)
        if (AssetManager.HasCabinetBg)
        {
            float cabW = 1200f;
            float cabH = 475f;
            float cabX = (GameConfig.ScreenWidth - cabW) / 2f; // 140px margin on left & right
            float cabY = 90f;                                  // Crown sits at y=90, bottom ends at y=535

            Rectangle cabSrc = new Rectangle(0, 0, AssetManager.CabinetBgTex.Width, AssetManager.CabinetBgTex.Height);
            Rectangle cabDest = new Rectangle(cabX, cabY, cabW, cabH);
            Raylib.DrawTexturePro(AssetManager.CabinetBgTex, cabSrc, cabDest, Vector2.Zero, 0f, Color.White);
        }

        // Title Banner positioned inside the upper shelf area of the cabinet
        string title = "NEW FLAVOR READY! SELECT A RECIPE";
        int titleWidth = AssetManager.MeasureGameText(title, 26);
        AssetManager.DrawGameText(title, (GameConfig.ScreenWidth - titleWidth) / 2, 185, 26, new Color(255, 235, 175, 255));

        Vector2 mousePos = Raylib.GetMousePosition();

        // 2. Draw the 3 Recipe Cards (exact 240x260 matching Program.cs click hitboxes)
        for (int i = 0; i < state.SelectedChoices.Count; i++)
        {
            var choice = state.SelectedChoices[i];
            Rectangle cardRect = new Rectangle(240 + (i * 280), 240, 240, 260);
            bool hovered = Raylib.CheckCollisionPointRec(mousePos, cardRect);

            // Slight upward lift on hover
            float hoverOffsetY = hovered ? -6f : 0f;
            Rectangle drawRect = new Rectangle(cardRect.X, cardRect.Y + hoverOffsetY, cardRect.Width, cardRect.Height);

            if (AssetManager.HasRecipeCard)
            {
                Rectangle cardSrc = new Rectangle(0, 0, AssetManager.RecipeCardTex.Width, AssetManager.RecipeCardTex.Height);
                Color cardTint = hovered ? new Color(255, 252, 235, 255) : new Color(245, 238, 225, 255);
                Raylib.DrawTexturePro(AssetManager.RecipeCardTex, cardSrc, drawRect, Vector2.Zero, 0f, cardTint);

                if (hovered)
                {
                    Raylib.DrawRectangleLinesEx(drawRect, 2, Color.Gold);
                }
            }
            else
            {
                Raylib.DrawRectangleRec(drawRect, hovered ? new Color(255, 245, 220, 255) : Color.RayWhite);
                Raylib.DrawRectangleLinesEx(drawRect, hovered ? 3 : 1, hovered ? Color.Gold : Color.DarkGray);
            }

            // Card Text Layout (padded 24px inside the decorative parchment border)
            int textX = (int)drawRect.X + 24;
            int topY = (int)drawRect.Y;

            // Flavor Title
            AssetManager.DrawGameText(choice.Name, textX, topY + 28, 22, new Color(90, 45, 20, 255));
            Raylib.DrawLine(textX, topY + 56, (int)(drawRect.X + drawRect.Width - 24), topY + 56, new Color(160, 120, 80, 180));

            // Buff Description (auto-wrapped so it fits neatly inside the 192px inner width)
            AssetManager.DrawGameText("Buff:", textX, topY + 68, 15, new Color(60, 35, 15, 255));
            DrawWrappedText(choice.BuffDescription, textX, topY + 88, 192, 14, new Color(25, 115, 45, 255));

            // Quest Objective
            AssetManager.DrawGameText("Quest Objective:", textX, topY + 142, 15, new Color(60, 35, 15, 255));
            AssetManager.DrawGameText(choice.QuestDescription, textX, topY + 162, 14, new Color(150, 35, 35, 255));

            // Bottom Choose Button
            Rectangle btnRect = new Rectangle(drawRect.X + 24, drawRect.Y + 204, 192, 30);
            Color btnCol = hovered ? new Color(65, 145, 65, 255) : new Color(95, 60, 35, 255);
            Raylib.DrawRectangleRec(btnRect, btnCol);
            Raylib.DrawRectangleLinesEx(btnRect, 1, new Color(235, 205, 150, 255));

            string btnText = "BAKE RECIPE";
            int btnTextW = AssetManager.MeasureGameText(btnText, 13);
            AssetManager.DrawGameText(btnText, (int)(btnRect.X + (btnRect.Width - btnTextW) / 2f), (int)btnRect.Y + 9, 13, Color.White);
        }
    }

    private static void DrawWrappedText(string text, int x, int y, int maxWidth, int fontSize, Color color)
    {
        string[] words = text.Split(' ');
        string line = "";
        int lineY = y;

        foreach (string word in words)
        {
            string testLine = string.IsNullOrEmpty(line) ? word : $"{line} {word}";
            if (AssetManager.MeasureGameText(testLine, fontSize) > maxWidth)
            {
                AssetManager.DrawGameText(line, x, lineY, fontSize, color);
                line = word;
                lineY += fontSize + 4;
            }
            else
            {
                line = testLine;
            }
        }

        if (!string.IsNullOrEmpty(line))
        {
            AssetManager.DrawGameText(line, x, lineY, fontSize, color);
        }
    }
}