using Godot;

namespace PCShop.View;

/// <summary>One material per name, shared by every model. Models only carry material names; the surface is decided here.</summary>
public static class Mats
{
    private static readonly Dictionary<string, Material> Cache = [];
    private static Shader? _surface;

    public static Texture2D Tex(string path) => GD.Load<Texture2D>("res://Assets/Textures/" + path);
    private static Color C(float r, float g, float b, float a = 1) => new Color(r, g, b, a).LinearToSrgb();

    /// <summary>A surface that also receives light from shelf strips. Set is a texture set in Textures/Pbr, or null for a plain finish.</summary>
    public static ShaderMaterial Surface(string? set, float metres, Color tint, float rough = 1, float shift = 0, float metal = 0, float normal = 1, float specular = 0.5f)
    {
        var m = new ShaderMaterial { Shader = _surface ??= GD.Load<Shader>("res://Shaders/surface.gdshader") };
        if (set != null)
        {
            m.SetShaderParameter("albedo_tex", Tex($"Pbr/{set}_diff.jpg"));
            m.SetShaderParameter("normal_tex", Tex($"Pbr/{set}_nor.jpg"));
            m.SetShaderParameter("rough_tex", Tex($"Pbr/{set}_rough.jpg"));
        }
        m.SetShaderParameter("tint", tint);
        m.SetShaderParameter("uv_scale", 1f / metres);
        m.SetShaderParameter("roughness", rough);
        m.SetShaderParameter("rough_shift", shift);
        m.SetShaderParameter("metallic", metal);
        m.SetShaderParameter("normal_strength", normal);
        m.SetShaderParameter("specular", specular);
        return m;
    }

    public static ShaderMaterial Printed(string texture, float rough = 0.42f) => PrintedFrom(Tex(texture), rough);
    public static ShaderMaterial PrintedFrom(Texture2D texture, float rough = 0.42f)
    {
        var m = Surface(null, 1, Colors.White, rough);
        m.SetShaderParameter("albedo_tex", texture);
        return m;
    }

    public static StandardMaterial3D Glow(Color c, float energy) => new() { AlbedoColor = Colors.Black, EmissionEnabled = true, Emission = c, EmissionEnergyMultiplier = energy, Roughness = 0.6f };
    private static StandardMaterial3D Plain(Color c, float rough, float metal = 0, float specular = 0.5f) => new() { AlbedoColor = c, Roughness = rough, Metallic = metal, MetallicSpecular = specular };

    /// <summary>A lit screen showing a picture.</summary>
    public static StandardMaterial3D Lit(Texture2D t, float energy) => new() { ShadingMode = BaseMaterial3D.ShadingModeEnum.Unshaded, AlbedoTexture = t, AlbedoColor = new Color(energy, energy, energy) };

    private static ShaderMaterial Film()
    {
        var m = new ShaderMaterial { Shader = GD.Load<Shader>("res://Shaders/film.gdshader") };
        for (int i = 0; i < 5; i++) m.SetShaderParameter("abcde"[i].ToString(), Tex($"Screens/promo{i + 1}.jpg"));
        return m;
    }

    private static StandardMaterial3D Perforated(Color c, float metres = 0.032f) => new()
    {
        AlbedoTexture = Tex("Pbr/mesh_panel_diff.png"), AlbedoColor = c, Roughness = 0.45f, Metallic = 0.3f, Transparency = BaseMaterial3D.TransparencyEnum.AlphaHash, Uv1Scale = Vector3.One / metres, CullMode = BaseMaterial3D.CullModeEnum.Disabled,
        TextureFilter = BaseMaterial3D.TextureFilterEnum.LinearWithMipmapsAnisotropic,
    };

    /// <summary>A surface in the street: gets stained, wet and snowed on. Own is how much of the picture's own colour stays; the rest is the tint alone.</summary>
    private static ShaderMaterial Out(string? set, float metres, Color tint, float rough = 1, float metal = 0, float normal = 1, float own = 1, float stains = 1, Color? glow = null)
    {
        var m = new ShaderMaterial { Shader = _outdoor ??= GD.Load<Shader>("res://Shaders/outdoor.gdshader") };
        if (set != null)
        {
            m.SetShaderParameter("albedo_tex", Tex($"Pbr/{set}_diff.jpg"));
            m.SetShaderParameter("normal_tex", Tex($"Pbr/{set}_nor.jpg"));
            m.SetShaderParameter("rough_tex", Tex($"Pbr/{set}_rough.jpg"));
        }
        m.SetShaderParameter("noise", Tex("Screens/street_noise.png"));
        m.SetShaderParameter("tint", tint);
        m.SetShaderParameter("own", own);
        m.SetShaderParameter("uv_scale", 1f / metres);
        m.SetShaderParameter("roughness", rough);
        m.SetShaderParameter("metallic", metal);
        m.SetShaderParameter("normal_strength", normal);
        m.SetShaderParameter("stains", stains);
        if (glow is { } g) m.SetShaderParameter("glow", g);
        return m;
    }
    private static Shader? _outdoor;

    private static ShaderMaterial OutPrinted(string picture, Color glow) { var m = Out(null, 1, Colors.White, 0.4f, stains: 0.3f, glow: glow); m.SetShaderParameter("albedo_tex", Tex(picture)); return m; }

    private static ShaderMaterial Leaves(bool tree)
    {
        var m = new ShaderMaterial { Shader = GD.Load<Shader>("res://Shaders/leaves.gdshader") };
        m.SetShaderParameter("albedo_tex", Tex("Screens/leaves.png"));
        m.SetShaderParameter("noise", Tex("Screens/street_noise.png"));
        m.SetShaderParameter("round_light", tree ? 1f : 0f);
        m.SetShaderParameter("sway", tree ? 1f : 0.5f);
        return m;
    }

    private static ShaderMaterial Windows() { var m = new ShaderMaterial { Shader = GD.Load<Shader>("res://Shaders/window.gdshader") }; m.SetShaderParameter("noise", Tex("Screens/street_noise.png")); m.SetShaderParameter("shops", GD.Load<TextureLayered>("res://Assets/Textures/Screens/shop_rooms.png")); return m; }

    /// <summary>Window glass of the shop front, either the side to the street or the side to the shop.</summary>
    public static Material Pane(bool street)
    {
        string key = street ? "PaneOut" : "PaneIn";
        if (Cache.TryGetValue(key, out var have)) return have;
        var m = new ShaderMaterial { Shader = GD.Load<Shader>("res://Shaders/glass.gdshader") };
        m.SetShaderParameter("noise", Tex("Screens/street_noise.png"));
        m.SetShaderParameter("street_side", street);
        return Cache[key] = m;
    }

    /// <summary>One face of the open and closed sign.</summary>
    public static Material Sign(string face) { if (!Cache.TryGetValue(face, out var m)) Cache[face] = m = Printed($"Screens/{face}.jpg", 0.5f); return m; }

    private static Material? Street(string name) => name switch
    {
        "StreetGlass" => Windows(),
        "StreetSigns" => OutPrinted("Screens/street_signs.jpg", new Color(1.15f, 1.1f, 1.0f)),
        "StreetToLet" => OutPrinted("Screens/to_let.jpg", Colors.Black),
        "StreetLeaves" => Leaves(true),
        "StreetPlants" => Leaves(false),
        "StreetBrickRed" => Out("large_red_bricks", 1.15f, new Color(0.96f, 0.93f, 0.90f)),
        "StreetBrickDark" => Out("brick_wall_10", 1.25f, new Color(0.78f, 0.74f, 0.72f)),
        "StreetPlasterOchre" => Out("grey_plaster_03", 2.4f, new Color(0.89f, 0.71f, 0.46f), 1, 0, 0.8f, 0),
        "StreetPlasterRose" => Out("grey_plaster_03", 2.4f, new Color(0.84f, 0.61f, 0.54f), 1, 0, 0.8f, 0),
        "StreetPlasterWhite" => Out("grey_plaster_03", 2.4f, new Color(0.90f, 0.885f, 0.85f), 1, 0, 0.6f, 0),
        "StreetPlasterGreen" => Out("grey_plaster_03", 2.4f, new Color(0.62f, 0.70f, 0.61f), 1, 0, 0.8f, 0),
        "StreetPlasterGrey" => Out("grey_plaster_03", 2.4f, new Color(0.66f, 0.685f, 0.70f), 1, 0, 0.8f, 0),
        "StreetPlasterDark" => Out("grey_plaster_03", 2.4f, new Color(0.27f, 0.29f, 0.31f), 0.9f, 0, 0.8f, 0),
        "StreetStone" => Out("concrete_wall_006", 1.8f, new Color(0.78f, 0.745f, 0.68f), 1, 0, 0.8f, 0),
        "StreetFloor" => Out("concrete_pavement", 2.6f, new Color(0.70f, 0.69f, 0.67f)),
        "StreetWhite" => Out("paint_wall", 0.9f, new Color(0.90f, 0.895f, 0.87f), 0.7f, 0, 0.3f, 0, 0.6f),
        "StreetDark" => Out("paint_wall", 0.9f, new Color(0.17f, 0.18f, 0.19f), 0.6f, 0, 0.3f, 0, 0.6f),
        "StreetGreen" => Out("paint_wall", 0.9f, new Color(0.14f, 0.32f, 0.25f), 0.55f, 0, 0.3f, 0, 0.6f),
        "StreetBlue" => Out("paint_wall", 0.9f, new Color(0.16f, 0.31f, 0.45f), 0.55f, 0, 0.3f, 0, 0.6f),
        "StreetParking" => Out("paint_wall", 0.9f, new Color(0.05f, 0.20f, 0.60f), 0.4f, 0, 0.2f, 0, 0.3f),
        "StreetRed" => Out("paint_wall", 0.9f, new Color(0.52f, 0.17f, 0.14f), 0.55f, 0, 0.3f, 0, 0.6f),
        "StreetShutterGreen" => Out("paint_wall", 0.9f, new Color(0.26f, 0.40f, 0.32f), 0.7f, 0, 0.3f, 0),
        "StreetShutter" => Out("brushed_steel", 0.5f, new Color(0.62f, 0.64f, 0.65f), 1.2f, 0.4f, 0.5f, 0),
        "StreetIron" => Out(null, 1, new Color(0.13f, 0.135f, 0.145f), 0.5f, 0.2f, 0, 1, 0.5f),
        "StreetSteel" => Out(null, 1, new Color(0.62f, 0.63f, 0.64f), 0.32f, 0.9f, 0, 1, 0.3f),
        "StreetZinc" => Out(null, 1, new Color(0.50f, 0.53f, 0.55f), 0.5f, 0.55f, 0, 1, 1),
        "StreetBrass" => Out(null, 1, new Color(0.86f, 0.70f, 0.40f), 0.28f, 1, 0, 1, 0.2f),
        "StreetSlate" => Out("brick_wall_10", 1.1f, new Color(0.33f, 0.36f, 0.40f), 0.8f, 0, 1.2f, 0),
        "StreetRoof" => Out("smooth_concrete_floor", 3f, new Color(0.42f, 0.42f, 0.42f), 1, 0, 1, 0),
        "StreetTerracotta" => Out("smooth_concrete_floor", 0.8f, new Color(0.70f, 0.40f, 0.27f), 1, 0, 0.6f, 0),
        "StreetSoil" => Out("smooth_concrete_floor", 0.6f, new Color(0.26f, 0.20f, 0.15f), 1, 0, 1, 0),
        "StreetBark" => Out("brushed_concrete_2", 0.55f, new Color(0.40f, 0.34f, 0.28f), 1, 0, 1.6f, 0),
        "StreetSignBoard" => Out("powder_coat", 0.12f, new Color(0.13f, 0.25f, 0.26f), 0.8f, 0, 0.5f, 0, 0.5f),
        "StreetClothRed" => Out("fabric_weave", 0.12f, new Color(0.67f, 0.17f, 0.14f), 1, 0, 0.6f, 0, 0.5f),
        "StreetClothBlue" => Out("fabric_weave", 0.12f, new Color(0.17f, 0.31f, 0.50f), 1, 0, 0.6f, 0, 0.5f),
        "StreetClothGreen" => Out("fabric_weave", 0.12f, new Color(0.19f, 0.40f, 0.29f), 1, 0, 0.6f, 0, 0.5f),
        "StreetClothWhite" => Out("fabric_weave", 0.12f, new Color(0.91f, 0.89f, 0.83f), 1, 0, 0.6f, 0, 0.5f),
        "StreetClothBlack" => Out("fabric_weave", 0.12f, new Color(0.12f, 0.125f, 0.135f), 0.8f, 0, 0.4f, 0, 0),
        "StreetClothTeal" => Out("fabric_weave", 0.12f, new Color(0.14f, 0.42f, 0.42f), 0.8f, 0, 0.4f, 0, 0),
        "StreetBikeRed" => new StandardMaterial3D { AlbedoColor = new Color(0.66f, 0.12f, 0.10f), Roughness = 0.3f, ClearcoatEnabled = true, Clearcoat = 0.6f, ClearcoatRoughness = 0.08f },
        "StreetBikeBlue" => new StandardMaterial3D { AlbedoColor = new Color(0.20f, 0.42f, 0.52f), Roughness = 0.3f, ClearcoatEnabled = true, Clearcoat = 0.6f, ClearcoatRoughness = 0.08f },
        "StreetLamp" => Glow(new Color(1.0f, 0.86f, 0.66f), 2.6f),
        _ => null,
    };

    /// <summary>Material of a scanned prop, described by the small JSON file next to its pictures.</summary>
    private static Material Prop(string name)
    {
        using var j = System.Text.Json.JsonDocument.Parse(Godot.FileAccess.GetFileAsString($"res://Assets/Textures/Props/{name}.json"));
        var r = j.RootElement;
        string? File(string key) => r.TryGetProperty(key, out var v) ? "Props/" + v.GetString() : null;
        var c = r.GetProperty("Color").EnumerateArray().Select(v => v.GetSingle()).ToArray();
        var m = new OrmMaterial3D { AlbedoColor = new Color(c[0], c[1], c[2], c[3]).LinearToSrgb(), TextureFilter = BaseMaterial3D.TextureFilterEnum.LinearWithMipmapsAnisotropic };
        if (File("Diff") is { } diff) m.AlbedoTexture = Tex(diff);
        if (File("Arm") is { } arm) { m.OrmTexture = Tex(arm); m.AOEnabled = true; m.AOLightAffect = 0.3f; }
        if (File("Nor") is { } nor) { m.NormalEnabled = true; m.NormalTexture = Tex(nor); }
        string alpha = r.GetProperty("Alpha").GetString()!;
        if (name.Contains("glass")) return new StandardMaterial3D { Transparency = BaseMaterial3D.TransparencyEnum.Alpha, AlbedoColor = new Color(0.85f, 0.92f, 0.95f, 0.16f), Roughness = 0.05f, MetallicSpecular = 0.6f };
        if (alpha != "OPAQUE") { m.Transparency = BaseMaterial3D.TransparencyEnum.AlphaScissor; m.AlphaScissorThreshold = 0.4f; m.AlphaAntialiasingMode = BaseMaterial3D.AlphaAntiAliasing.AlphaToCoverage; }
        if (r.GetProperty("TwoSided").GetBoolean() || alpha != "OPAQUE") m.CullMode = BaseMaterial3D.CullModeEnum.Disabled;
        if (name.Contains("leaves") || name.Contains("plant_01_leaves")) { m.BacklightEnabled = true; m.Backlight = new Color(0.10f, 0.14f, 0.04f); }
        return m;
    }

    /// <summary>Skin, clothes and hair of a character: "f001_body", "f001_head" or "f001_opacity". "f001_body@1" and "@2" wear something else.</summary>
    private static ShaderMaterial Skin(string name)
    {
        string look = name[..name.IndexOf('_')], part = name[(name.IndexOf('_') + 1)..], outfit = "";
        if (part.IndexOf('@') is var at and > 0) { outfit = "_" + part[(at + 1)..]; part = part[..at]; }
        Texture2D Pic(string file) => GD.Load<Texture2D>("res://Assets/People/" + file);
        ShaderMaterial With(string shader, Texture2D colour) { var m = new ShaderMaterial { Shader = GD.Load<Shader>($"res://Shaders/{shader}.gdshader") }; m.SetShaderParameter("color_map", colour); return m; }
        if (part == "opacity")
        {
            var strands = Pic(look + "_opacity_color.png");
            var hair = With("hair", strands);
            hair.NextPass = With("hairends", strands);
            return hair;
        }
        var skin = With("person", Pic($"{look}_{part}_color{outfit}.jpg"));
        skin.SetShaderParameter("normal_map", Pic($"{look}_{part}_normal.jpg"));
        skin.SetShaderParameter("gloss_map", Pic($"{look}_{part}_gloss.jpg"));
        skin.SetShaderParameter("metal", part == "body" ? 0.8f : 0);
        return skin;
    }

    private static Material? Make(string name) => name switch
    {
        "Oak" => Surface("oak_veneer_01", 0.9f, new Color(1.0f, 0.90f, 0.78f), 0.35f, 0.30f, 0, 0.5f), // varnish evens out the gloss: with the full contrast of the map single grain lines shine like scratches
        "Chipboard" => Surface("kraft", 0.7f, new Color(1.0f, 0.93f, 0.80f), 1, 0, 0, 0.3f),
        "Cardboard" => Surface("kraft", 0.5f, new Color(1, 1, 1), 1, 0, 0, 0.8f),
        "Graphite" => Surface("powder_coat", 0.1f, C(0.115f, 0.125f, 0.138f) * 1.35f, 0.95f, 0, 0.0f, 0.7f),
        "GraphiteDark" => Plain(C(0.012f, 0.013f, 0.014f), 0.7f),
        "ShelfBack" => Surface("paint_wall", 0.9f, new Color(1.0f, 0.985f, 0.95f), 0.9f, 0, 0, 0.6f),
        "WhiteMetal" or "RevealPaint" => Surface("paint_wall", 0.9f, new Color(0.99f, 0.985f, 0.965f), 0.75f, 0, 0, 0.3f),
        "SteelBrushed" => Surface("brushed_steel", 0.25f, new Color(0.96f, 0.96f, 0.97f), 1, 0, 1, 1),
        "Chrome" => Plain(C(0.62f, 0.62f, 0.63f), 0.12f, 1),
        "OrangeBeam" => Plain(C(0.70f, 0.16f, 0.02f), 0.42f),
        "Rubber" => Plain(C(0.018f, 0.018f, 0.018f), 0.9f),
        "Teal" => Surface("powder_coat", 0.1f, new Color(0.18f, 1.25f, 1.15f), 0.85f, 0, 0, 0.4f),
        "TealMat" => Surface("fabric_weave", 0.12f, new Color(0.26f, 0.62f, 0.60f), 0.95f, 0, 0, 0.5f),
        "Pegboard" => Surface("pegboard", 0.1016f, new Color(1, 0.99f, 0.96f), 1),
        "LabelHolder" => Plain(C(0.06f, 0.065f, 0.07f), 0.5f, 0, 0.3f),
        "PaperWhite" => Plain(C(0.78f, 0.78f, 0.76f), 0.8f),
        "BlackPlastic" => Plain(C(0.014f, 0.0145f, 0.016f), 0.42f),
        "GreyPlastic" => Plain(C(0.20f, 0.21f, 0.22f), 0.5f),
        "BubbleWrap" => Plain(C(0.72f, 0.78f, 0.80f), 0.18f),
        "ToolRed" => Plain(C(0.48f, 0.025f, 0.02f), 0.32f),
        "ToolYellow" => Plain(C(0.70f, 0.38f, 0.02f), 0.38f),
        "LedStrip" => new ShaderMaterial { Shader = GD.Load<Shader>("res://Shaders/ledstrip.gdshader") },
        "LedWash" => new ShaderMaterial { Shader = GD.Load<Shader>("res://Shaders/ledwash.gdshader") },
        "LightPanel" => Glow(new Color(1.0f, 0.97f, 0.93f), 3.4f),
        "PCBoard" => Surface("pcb", 0.16f, new Color(1.0f, 1.0f, 1.02f), 1.0f, 0, 0, 0.8f, 0.6f),
        "MeshBlack" or "MeshWhite" => Perforated(name == "MeshWhite" ? new Color(0.92f, 0.93f, 0.93f) : new Color(0.20f, 0.205f, 0.215f)),
        "CaseGlass" => new StandardMaterial3D { Transparency = BaseMaterial3D.TransparencyEnum.Alpha, AlbedoColor = new Color(0.10f, 0.115f, 0.13f, 0.30f), Roughness = 0.04f, MetallicSpecular = 0.6f, CullMode = BaseMaterial3D.CullModeEnum.Disabled },
        "Acrylic" => new StandardMaterial3D { Transparency = BaseMaterial3D.TransparencyEnum.Alpha, AlbedoColor = new Color(0.9f, 0.95f, 0.95f, 0.10f), Roughness = 0.05f },
        "WaterBlue" => new StandardMaterial3D { Transparency = BaseMaterial3D.TransparencyEnum.Alpha, AlbedoColor = new Color(0.45f, 0.72f, 0.88f, 0.42f), Roughness = 0.06f, MetallicSpecular = 0.6f },
        "ChairLeather" => Surface("fabric_weave", 0.02f, new Color(0.13f, 0.135f, 0.145f), 0.62f, 0, 0, 0.35f),
        "ChairAccent" => Surface("fabric_weave", 0.02f, new Color(0.11f, 0.50f, 0.47f), 0.66f, 0, 0, 0.35f),
        "ChairMat" => Surface("powder_coat", 0.08f, new Color(0.17f, 0.175f, 0.185f), 1f, 0, 0, 1f),
        "ChairIvory" => Surface("fabric_weave", 0.02f, new Color(0.88f, 0.86f, 0.81f), 0.60f, 0, 0, 0.3f),
        "ChairMesh" => Perforated(new Color(0.13f, 0.135f, 0.15f), 0.014f),
        "SofaCloth" => Surface("fabric_weave", 0.085f, new Color(0.47f, 0.49f, 0.53f), 1f, 0, 0, 1f, 0.25f),
        "SofaTeal" => Surface("fabric_weave", 0.085f, new Color(0.16f, 0.55f, 0.53f), 1f, 0, 0, 1f, 0.25f),
        "SofaMustard" => Surface("fabric_weave", 0.085f, new Color(0.90f, 0.62f, 0.20f), 1f, 0, 0, 1f, 0.25f),
        "RugPile" => Surface("fabric_weave", 0.10f, new Color(0.30f, 0.52f, 0.54f), 1f, 0, 0, 1f, 0.2f),
        "RugEdge" => Surface("fabric_weave", 0.10f, new Color(1.0f, 0.92f, 0.78f), 1f, 0, 0, 1f, 0.2f),
        "ClothBlack" => Surface("fabric_weave", 0.05f, new Color(0.16f, 0.165f, 0.18f), 1f, 0, 0, 0.6f, 0.3f),
        "BagPaper" => Surface("kraft", 0.5f, new Color(0.96f, 0.93f, 0.88f), 1, 0, 0, 0.4f),
        "VanLivery" => new StandardMaterial3D { AlbedoTexture = Tex("Screens/van_livery.jpg"), Roughness = 0.25f, ClearcoatEnabled = true, Clearcoat = 0.5f, ClearcoatRoughness = 0.08f },
        "VanLivery2" => new StandardMaterial3D { AlbedoTexture = Tex("Screens/van_livery2.jpg"), Roughness = 0.25f, ClearcoatEnabled = true, Clearcoat = 0.5f, ClearcoatRoughness = 0.08f },
        "VanPaint" => new StandardMaterial3D { AlbedoColor = new Color(0.91f, 0.914f, 0.91f), Roughness = 0.28f, ClearcoatEnabled = true, Clearcoat = 0.7f, ClearcoatRoughness = 0.05f },
        "VanGlass" => Plain(C(0.012f, 0.015f, 0.018f), 0.04f, 0.0f, 0.8f),
        "PhoneScreen" => Glow(new Color(0.55f, 0.75f, 0.95f), 0.9f),
        "ServiceSigns" => Printed("Screens/service_signs.png", 0.45f),
        "ServiceSignsLit" => new StandardMaterial3D { AlbedoTexture = Tex("Screens/service_signs.png"), Roughness = 0.4f, EmissionEnabled = true, EmissionTexture = Tex("Screens/service_signs.png"), EmissionEnergyMultiplier = 1.15f },
        "ServiceArt" => Printed("Screens/service_art.jpg", 0.55f),
        // Things on the ceiling get their light from the whole room, as the ceiling itself does, not only from the floor below them: most of it
        // is their own, and only a hint of the wooden floor is thrown back. Otherwise white paint would look brown.
        "CeilingWhite" => new StandardMaterial3D { AlbedoColor = new Color(0.38f, 0.38f, 0.375f), Roughness = 0.55f, EmissionEnabled = true, Emission = new Color(0.585f, 0.585f, 0.575f) },
        "CeilingGrey" => new StandardMaterial3D { AlbedoColor = new Color(0.25f, 0.25f, 0.25f), Roughness = 0.7f, EmissionEnabled = true, Emission = new Color(0.32f, 0.32f, 0.32f) },
        "Soffit" => new StandardMaterial3D { AlbedoColor = new Color(0.40f, 0.40f, 0.395f), Roughness = 0.85f, EmissionEnabled = true, Emission = new Color(0.52f, 0.52f, 0.515f) },
        "Cove" => new StandardMaterial3D { ShadingMode = BaseMaterial3D.ShadingModeEnum.Unshaded, AlbedoColor = new Color(0.60f, 0.595f, 0.58f) },
        "ExtinguisherRed" => new StandardMaterial3D { AlbedoColor = new Color(0.72f, 0.07f, 0.05f), Roughness = 0.28f, ClearcoatEnabled = true, Clearcoat = 0.6f, ClearcoatRoughness = 0.06f },
        "ToolGreen" => Plain(new Color(0.15f, 0.6f, 0.3f), 0.5f),
        "FittingWhite" => Plain(new Color(0.92f, 0.92f, 0.905f), 0.42f),
        "FittingGrey" => Plain(new Color(0.72f, 0.735f, 0.74f), 0.5f),
        "PosterArt" => Printed("Screens/poster1.jpg", 0.55f),
        "ScreenPromo" => Film(),
        "ScreenGame" => new ShaderMaterial { Shader = GD.Load<Shader>("res://Shaders/gamescreen.gdshader") },
        "Glass" => new StandardMaterial3D { Transparency = BaseMaterial3D.TransparencyEnum.Alpha, AlbedoColor = new Color(0.80f, 0.93f, 0.90f, 0.055f), Roughness = 0.03f, MetallicSpecular = 0.55f, CullMode = BaseMaterial3D.CullModeEnum.Disabled },
        _ => null,
    };

    /// <summary>How bright everything with a plug is at full power.</summary>
    private static readonly Dictionary<Material, float> Bright = [];

    /// <summary>Lights or dims all screens, lamps and glowing signs of the shop. Street lamps, cars, phones and the exit signs have their own power.</summary>
    public static void Power(float level) { foreach (var (name, m) in Cache) Power(name, m, level); }

    private static void Power(string name, Material m, float level)
    {
        if (name is "ServiceSignsLit" or "PhoneScreen" || name.StartsWith("Street") || name.StartsWith("P_street") || name.StartsWith("Van")) return;
        if (m is ShaderMaterial s) { if (name is "ScreenPromo" or "ScreenGame") s.SetShaderParameter("light", (name == "ScreenPromo" ? 1.35f : 1.6f) * level); return; }
        if (m is not BaseMaterial3D b || !b.EmissionEnabled && b.ShadingMode != BaseMaterial3D.ShadingModeEnum.Unshaded) return;
        // The ceiling gets some daylight as well.
        if (name is "CeilingWhite" or "CeilingGrey" or "Cove" or "Soffit") level = 0.10f + 0.90f * level;
        if (b.EmissionEnabled) { if (!Bright.TryGetValue(b, out float full)) Bright[b] = full = b.EmissionEnergyMultiplier; b.EmissionEnergyMultiplier = full * level; }
        else { if (!Bright.TryGetValue(b, out float full)) Bright[b] = full = b.AlbedoColor.G; b.AlbedoColor = new Color(full * level, full * level, full * level); }
    }

    /// <summary>Returns the shared material for a model surface: a library surface when one exists, else the model's own.</summary>
    public static Material For(string name, Material? own = null)
    {
        if (Cache.TryGetValue(name, out var m)) return m;
        if (name.StartsWith("Chair_")) m = Surface("fabric_weave", name[6..] == "6D7B86" ? 0.045f : 0.02f, new Color(name[6..]) * 1.05f, name[6..] == "6D7B86" ? 1 : 0.64f, 0, 0, 0.4f);
        else if (name.StartsWith("Keys_")) m = Printed($"Screens/{name.ToLowerInvariant()}.jpg", 0.55f);
        else if (name.StartsWith("Screen_")) m = Lit(Tex($"Screens/{name[7..]}.jpg"), 1.25f);
        else if (name.StartsWith("P_")) m = Prop(name[2..]);
        else if (name.StartsWith("C_")) m = Skin(name[2..]);
        Cache[name] = m ??= Make(name) ?? Street(name) ?? own ?? throw new KeyNotFoundException("No material called " + name);
        if (m.ResourceName == "") m.ResourceName = name; // models are asked later which part is which
        if (Mains.Level < 1) Power(name, m, Mains.Level);
        return m;
    }
}
