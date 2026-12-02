// Varianta A: o scenă de noapte

using OpenTK.Mathematics;
using OpenTK.Windowing.GraphicsLibraryFramework;

namespace Egc;

/// <summary>
/// Tema, varianta A: piațetă noaptea cu 3 tipuri de lumină (Shaders/night.frag):
///   - lună (lumină direcțională),
///   - 4 felinare (lumini punctiforme cu atenuare, aprindere/stingere lină pe rând cu Tween),
///   - lanternă pe cameră (lumină spot cu margine netedă).
/// </summary>
public sealed class NightScene : Scene
{
    private const string ToggleLamps = "felinarele: aprindere / stingere (Tween pe rând)";
    private const string ToggleSpot = "lanterna: pornit / oprit (Tween)";
    private const string ToggleMoon = "luna: pornit / oprit (Tween)";

    private static readonly Vector3[] LampPositions =
    {
        new(-3.6f, 2.35f, -3.6f),
        new( 3.6f, 2.35f, -3.6f),
        new( 3.6f, 2.35f,  3.6f),
        new(-3.6f, 2.35f,  3.6f),
    };

    private static readonly Vector3 LampBaseColor = new(1.0f, 0.76f, 0.38f);
    private static readonly Vector3 MoonBaseColor = new(0.62f, 0.75f, 1.0f);

    private readonly Tween[] _lampTweens = new Tween[LampPositions.Length];
    private readonly float[] _lampDelay = new float[LampPositions.Length];
    private readonly bool[] _lampPending = new bool[LampPositions.Length];
    private readonly SceneObject[] _bulbs = new SceneObject[LampPositions.Length];

    private Tween _spotTween = null!;
    private Tween _moonTween = null!;
    private SceneObject _moonOrb = null!;

    private bool _lampsOn = true;
    private bool _spotOn = true;
    private bool _moonOn = true;

    private float _time;
    private float _moonAngle = 0.65f;

    public override string Name => "tema A – piațetă noaptea";

    public override IEnumerable<string> ActionNames => new[] { ToggleLamps, ToggleSpot, ToggleMoon };

    public override string Status =>
        $"felinare: {(_lampsOn ? "pornite" : "oprite")} | lanternă: {(_spotOn ? "pornită" : "oprită")} | lună: {(_moonOn ? "pornită" : "oprită")}";

    private static float SmoothStep(float t) => t * t * (3.0f - 2.0f * t);

    protected override void Load(Input input)
    {
        CameraPosition = new Vector3(0.0f, 4.6f, 9.5f);
        CameraTarget = new Vector3(0.0f, 1.0f, 0.0f);

        input.Bind(ToggleLamps, Keys.D1);
        input.Bind(ToggleSpot, Keys.D2);
        input.Bind(ToggleMoon, Keys.D3);

        // Materialul scenei de noapte (Shaders/night.frag) + parametri reglabili cu săgețile.
        Material night = AddMaterial("noapte", "phong.vert", "night.frag")
            .Param("uMoonStrength", 0.0f, 1.0f, 0.35f)
            .Param("uSpotAngle", 5.0f, 45.0f, 18.0f)
            .Param("uKs", 0.0f, 1.5f, 0.55f)
            .Param("uShininess", 2.0f, 128.0f, 32.0f);

        // Tween-urile pornesc din starea aprins (1.0).
        for (int i = 0; i < LampPositions.Length; i++)
        {
            _lampTweens[i] = Tween.Float(1.0f, 1.0f, 0.01f, SmoothStep);
        }
        _spotTween = Tween.Float(1.0f, 1.0f, 0.01f, SmoothStep);
        _moonTween = Tween.Float(1.0f, 1.0f, 0.01f, SmoothStep);

        // --- Forme reutilizabile ---------------------------------------------------------------
        Mesh floorMesh = AddMesh(Shapes.Quad(18.0f, 18.0f));
        Mesh cubeMesh = AddMesh(Shapes.Cube());
        Mesh sphereMesh = AddMesh(Shapes.Sphere(0.55f, 32, 16));
        Mesh torusMesh = AddMesh(Shapes.Torus(0.55f, 0.18f, 40, 20));
        Mesh bulbMesh = AddMesh(Shapes.Sphere(0.15f, 16, 8));
        Mesh moonMesh = AddMesh(Shapes.Sphere(0.6f, 24, 12));

        // --- 1. Piațeta (podeaua) --------------------------------------------------------------
        SceneObject ground = AddObject("piațetă", floorMesh, night);
        ground.Transform.Rotation = new Vector3(-90.0f, 0.0f, 0.0f);
        ground.Tint = new Color4(0.36f, 0.38f, 0.42f, 1.0f);
        ground.ShowNormals = false;

        // --- 2. Monumentul central (scalări neuniforme pentru testarea uNormalMatrix) ----------
        SceneObject plinth = AddObject("soclu", cubeMesh, night);
        plinth.Transform.Position = new Vector3(0.0f, 0.18f, 0.0f);
        plinth.Transform.Scale = new Vector3(2.4f, 0.36f, 2.4f);
        plinth.Tint = new Color4(0.52f, 0.5f, 0.48f, 1.0f);

        SceneObject column = AddObject("coloană", cubeMesh, night);
        column.Transform.Position = new Vector3(0.0f, 0.96f, 0.0f);
        column.Transform.Scale = new Vector3(0.55f, 1.2f, 0.55f);
        column.Tint = new Color4(0.6f, 0.58f, 0.55f, 1.0f);

        SceneObject capLens = AddObject("capitel lentilă", sphereMesh, night);
        capLens.Transform.Position = new Vector3(0.0f, 1.68f, 0.0f);
        capLens.Transform.Scale = new Vector3(1.25f, 0.35f, 1.25f);
        capLens.Tint = new Color4(0.35f, 0.72f, 0.76f, 1.0f);

        SceneObject sculpture = AddObject("sculptură tor", torusMesh, night);
        sculpture.Transform.Position = new Vector3(0.0f, 2.45f, 0.0f);
        sculpture.Transform.Rotation = new Vector3(25.0f, 0.0f, 0.0f);
        sculpture.Spin = new Vector3(0.0f, 28.0f, 0.0f);
        sculpture.Tint = new Color4(0.88f, 0.42f, 0.25f, 1.0f);

        // --- 3. Două bănci (ierarhie părinte-copil + scalări neuniforme) -----------------------
        AddBench("bancă stânga", new Vector3(-2.6f, 0.0f, 0.0f), 90.0f, cubeMesh, night);
        AddBench("bancă dreapta", new Vector3(2.6f, 0.0f, 0.0f), -90.0f, cubeMesh, night);

        // --- 4. Ziduri / clădiri joase în fundal (prind conul lanternei) -----------------------
        SceneObject backWall = AddObject("zid fundal", cubeMesh, night);
        backWall.Transform.Position = new Vector3(0.0f, 1.2f, -6.2f);
        backWall.Transform.Scale = new Vector3(7.5f, 2.4f, 0.45f);
        backWall.Tint = new Color4(0.46f, 0.42f, 0.38f, 1.0f);

        SceneObject sideHouse = AddObject("clădire stânga", cubeMesh, night);
        sideHouse.Transform.Position = new Vector3(-6.2f, 1.6f, -2.5f);
        sideHouse.Transform.Scale = new Vector3(1.8f, 3.2f, 4.2f);
        sideHouse.Tint = new Color4(0.42f, 0.45f, 0.52f, 1.0f);

        SceneObject rightPavilion = AddObject("pavilion dreapta", cubeMesh, night);
        rightPavilion.Transform.Position = new Vector3(6.0f, 1.3f, -2.2f);
        rightPavilion.Transform.Scale = new Vector3(1.6f, 2.6f, 3.2f);
        rightPavilion.Tint = new Color4(0.5f, 0.43f, 0.4f, 1.0f);

        // --- 5. Cele 4 felinare ----------------------------------------------------------------
        for (int i = 0; i < LampPositions.Length; i++)
        {
            Vector3 p = LampPositions[i];

            SceneObject baseBlock = AddObject($"bază felinar {i + 1}", cubeMesh, night);
            baseBlock.Transform.Position = new Vector3(p.X, 0.12f, p.Z);
            baseBlock.Transform.Scale = new Vector3(0.38f, 0.24f, 0.38f);
            baseBlock.Tint = new Color4(0.24f, 0.25f, 0.28f, 1.0f);

            SceneObject pole = AddObject($"stâlp felinar {i + 1}", cubeMesh, night);
            pole.Transform.Position = new Vector3(p.X, p.Y * 0.5f, p.Z);
            pole.Transform.Scale = new Vector3(0.11f, p.Y - 0.1f, 0.11f);
            pole.Tint = new Color4(0.2f, 0.22f, 0.25f, 1.0f);

            SceneObject roof = AddObject($"capac felinar {i + 1}", cubeMesh, night);
            roof.Transform.Position = new Vector3(p.X, p.Y + 0.18f, p.Z);
            roof.Transform.Scale = new Vector3(0.42f, 0.08f, 0.42f);
            roof.Tint = new Color4(0.18f, 0.2f, 0.23f, 1.0f);

            // Becul: desenat fără iluminare (Basic), ca sursă vizibilă.
            _bulbs[i] = AddObject($"bec {i + 1}", bulbMesh);
            _bulbs[i].Transform.Position = p;
            _bulbs[i].ShowNormals = false;
        }

        // --- 6. Luna vizibilă pe cer -----------------------------------------------------------
        _moonOrb = AddObject("luna", moonMesh);
        _moonOrb.ShowNormals = false;
    }

    private void AddBench(string name, Vector3 position, float rotationY, Mesh cubeMesh, Material material)
    {
        SceneObject root = AddObject(name, null);
        root.Transform.Position = position;
        root.Transform.Rotation = new Vector3(0.0f, rotationY, 0.0f);

        var wood = new Color4(0.55f, 0.35f, 0.2f, 1.0f);
        var iron = new Color4(0.22f, 0.23f, 0.26f, 1.0f);

        SceneObject seat = AddObject($"{name} șezut", cubeMesh, root);
        seat.Material = material;
        seat.Transform.Position = new Vector3(0.0f, 0.48f, 0.0f);
        seat.Transform.Scale = new Vector3(1.8f, 0.09f, 0.52f);
        seat.Tint = wood;

        SceneObject back = AddObject($"{name} spătar", cubeMesh, root);
        back.Material = material;
        back.Transform.Position = new Vector3(0.0f, 0.86f, -0.22f);
        back.Transform.Rotation = new Vector3(-12.0f, 0.0f, 0.0f);
        back.Transform.Scale = new Vector3(1.8f, 0.45f, 0.08f);
        back.Tint = wood;

        foreach (float side in new[] { -0.72f, 0.72f })
        {
            SceneObject leg = AddObject($"{name} picior", cubeMesh, root);
            leg.Material = material;
            leg.Transform.Position = new Vector3(side, 0.23f, 0.0f);
            leg.Transform.Scale = new Vector3(0.1f, 0.46f, 0.44f);
            leg.Tint = iron;
        }
    }

    public override void Update(float dt, Input input)
    {
        base.Update(dt, input);
        _time += dt;

        // Tasta K (Light.Orbiting) pornește/oprește deplasarea lentă a lunii pe cer.
        if (Light.Orbiting)
        {
            _moonAngle += dt * 0.15f;
        }

        if (input.WasPressed(ToggleLamps))
        {
            _lampsOn = !_lampsOn;
            for (int i = 0; i < LampPositions.Length; i++)
            {
                _lampDelay[i] = i * 0.25f;
                _lampPending[i] = true;
            }
            ConsolePanel.PrintMessage($"felinare: {(_lampsOn ? "se aprind pe rând" : "se sting pe rând")}");
        }

        if (input.WasPressed(ToggleSpot))
        {
            _spotOn = !_spotOn;
            _spotTween.GoTo(_spotOn ? 1.0f : 0.0f, 0.4f);
            ConsolePanel.PrintMessage($"lanterna: {(_spotOn ? "pornită" : "oprită")}");
        }

        if (input.WasPressed(ToggleMoon))
        {
            _moonOn = !_moonOn;
            _moonTween.GoTo(_moonOn ? 1.0f : 0.0f, 0.9f);
            ConsolePanel.PrintMessage($"luna: {(_moonOn ? "pornită" : "oprită")}");
        }

        // Actualizarea Tween-urilor cu timpul de joc (dt).
        for (int i = 0; i < LampPositions.Length; i++)
        {
            if (_lampPending[i])
            {
                _lampDelay[i] -= dt;
                if (_lampDelay[i] <= 0.0f)
                {
                    _lampPending[i] = false;
                    _lampTweens[i].GoTo(_lampsOn ? 1.0f : 0.0f, 0.7f);
                }
            }
            _lampTweens[i].Update(dt);

            float power = LampPower(i);
            float visual = 0.14f + 0.86f * power;
            _bulbs[i].Tint = new Color4(
                LampBaseColor.X * visual,
                LampBaseColor.Y * visual,
                LampBaseColor.Z * visual,
                1.0f);
        }

        _spotTween.Update(dt);
        _moonTween.Update(dt);

        Vector3 moonDir = MoonDirection();
        _moonOrb.Transform.Position = -moonDir * 14.0f;
        float m = 0.12f + 0.88f * _moonTween.Scalar;
        _moonOrb.Tint = new Color4(MoonBaseColor.X * m, MoonBaseColor.Y * m, MoonBaseColor.Z * m, 1.0f);
    }

    private float LampPower(int index)
    {
        float basePower = _lampTweens[index].Scalar;
        float flicker = 0.92f + 0.08f * MathF.Sin(_time * (5.2f + index * 1.9f) + index * 1.3f);
        return basePower * flicker;
    }

    private Vector3 MoonDirection() =>
        Vector3.Normalize(new Vector3(MathF.Cos(_moonAngle) * 0.55f, -0.82f, MathF.Sin(_moonAngle) * 0.55f));

    public override void SetFrameUniforms(UniformSet frame)
    {
        float moon = _moonTween.Scalar;

        frame.Set("uAmbient", new Vector3(0.04f, 0.05f, 0.09f) * (0.4f + 0.6f * moon));
        frame.Set("uMoonDir", MoonDirection());
        frame.Set("uMoonColor", MoonBaseColor * moon);

        frame.Set("uLampColor", LampBaseColor);
        for (int i = 0; i < LampPositions.Length; i++)
        {
            frame.Set($"uLampPos[{i}]", LampPositions[i]);
            frame.Set($"uLampPower[{i}]", LampPower(i));
        }

        Vector3 spotDir = Vector3.Normalize(CameraTarget - Camera.Position);
        frame.Set("uSpotPos", Camera.Position);
        frame.Set("uSpotDir", spotDir);
        frame.Set("uSpotPower", _spotTween.Scalar);
    }

    public override IEnumerable<string> Describe()
    {
        yield return $"Obiecte        : {Objects.Count}   materiale: {Materials.Count}";
        yield return $"Luna           : {(_moonOn ? "pornită" : "oprită")} (factor {_moonTween.Scalar:0.00}), mișcare {(Light.Orbiting ? "pornită" : "oprită")}";
        yield return $"Felinare       : {(_lampsOn ? "pornite" : "oprite")} " +
                     $"[{_lampTweens[0].Scalar:0.00}, {_lampTweens[1].Scalar:0.00}, {_lampTweens[2].Scalar:0.00}, {_lampTweens[3].Scalar:0.00}]";
        yield return $"Lanternă       : {(_spotOn ? "pornită" : "oprită")} (factor {_spotTween.Scalar:0.00})";
    }
}