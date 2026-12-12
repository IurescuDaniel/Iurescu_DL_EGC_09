// Varianta A - scena de noapte
using OpenTK.Mathematics;
using OpenTK.Windowing.GraphicsLibraryFramework;

namespace Egc;

// O piateta noaptea, cu trei feluri de lumina, calculate in night.frag (Blinn-Phong pe fragment):
//  - luna: lumina directionala, slaba si albastruie (fara atenuare);
//  - 4 felinare: lumini punctiforme cu atenuare, se aprind / sting lin, pe rand (Space);
//  - lanterna: spot legat de camera, din pozitia camerei spre tinta (T).
// Uniformele luminilor le pun in materialul "noapte", nu in uniformele cadrului, ca sa nu ajunga
// si la shaderul de baza (altfel apar in consola ca uniforme inexistente).
public sealed class NightScene : Scene
{
    private const string ToggleLamps = "felinarele: aprinde / stinge (pe rand)";
    private const string ToggleSpot = "lanterna: pornita / oprita";

    private const int NrFelinare = 4;            // la fel ca LAMPS din night.frag
    private const float InaltimeBec = 3.1f;
    private const float DurataFelinar = 0.8f;    // secunde pentru aprindere / stingere
    private const float PauzaIntreFelinare = 0.4f;

    private static readonly Vector3 CuloareFelinar = new(1.0f, 0.72f, 0.38f);
    private static readonly Vector3 CuloareLuna = new(0.55f, 0.65f, 1.0f);
    private static readonly Vector3 DirectieLuna = new Vector3(-0.4f, -1.0f, -0.35f).Normalized();

    private Material _noapte = null!;

    private readonly Vector3[] _pozFelinare = new Vector3[NrFelinare];
    private readonly Tween[] _putere = new Tween[NrFelinare];
    private readonly float[] _asteptare = new float[NrFelinare];   // < 0 = nu asteapta nimic
    private readonly SceneObject[] _becuri = new SceneObject[NrFelinare];
    private bool _felinareAprinse = true;

    private Tween _lanterna = null!;
    private bool _lanternaPornita;

    private float _timp;   // timp de joc, pentru palpaire

    public override string Name => "tema A - scena de noapte";

    public override string Status =>
        $"felinare {(_felinareAprinse ? "aprinse" : "stinse")} | lanterna {(_lanternaPornita ? "pornita" : "oprita")}";

    public override IEnumerable<string> ActionNames => new[] { ToggleLamps, ToggleSpot };

    protected override void Load(Input input)
    {
        CameraPosition = new Vector3(0.0f, 6.5f, 14.0f);
        CameraTarget = new Vector3(0.0f, 1.0f, -1.0f);

        input.Bind(ToggleLamps, Keys.Space);
        input.Bind(ToggleSpot, Keys.T);

        _noapte = AddMaterial("noapte", "phong.vert", "night.frag")
            .Param("uMoonStrength", 0.0f, 1.5f, 0.4f)
            .Param("uSpotAngle", 5.0f, 40.0f, 15.0f)
            .Param("uKs", 0.0f, 1.5f, 0.35f)
            .Param("uShininess", 1.0f, 128.0f, 24.0f);
        _noapte.Uniforms.Set("uAmbient", new Vector3(0.05f, 0.06f, 0.09f));
        _noapte.Uniforms.Set("uMoonDir", DirectieLuna);
        _noapte.Uniforms.Set("uMoonColor", CuloareLuna);
        _noapte.Uniforms.Set("uLampColor", CuloareFelinar);

        Mesh cub = AddMesh(Shapes.Cube());
        Mesh sfera = AddMesh(Shapes.Sphere(1.0f, 32, 16));
        Mesh cilindru = AddMesh(Shapes.Cylinder(0.5f, 1.0f, 24));
        Mesh tor = AddMesh(Shapes.Torus(1.0f, 0.12f, 48, 16));
        Mesh podea = AddMesh(Shapes.Quad(30.0f, 30.0f));
        Mesh bec = AddMesh(Shapes.Sphere(0.18f, 16, 8));

        SceneObject ground = AddObject("podea", podea, _noapte);
        ground.Transform.Rotation = new Vector3(-90.0f, 0.0f, 0.0f);
        ground.Tint = new Color4(0.42f, 0.43f, 0.47f, 1.0f);
        ground.ShowNormals = false;

        // pavajul rotund din mijloc (cilindru turtit = scalare neuniforma)
        Parte("pavaj", cilindru, null, new Vector3(0.0f, 0.02f, 0.0f), new Vector3(9.0f, 0.04f, 9.0f),
              new Color4(0.6f, 0.58f, 0.55f, 1.0f));

        ConstruiesteFantana(cilindru, tor, sfera);

        Casa(cub, new Vector3(-7.5f, 0.0f, -7.0f), 15.0f, 4.0f, 3.2f, 3.0f,
             new Color4(0.85f, 0.78f, 0.62f, 1.0f), new Color4(0.55f, 0.22f, 0.18f, 1.0f));
        Casa(cub, new Vector3(0.0f, 0.0f, -9.0f), 0.0f, 5.0f, 3.8f, 3.2f,
             new Color4(0.75f, 0.8f, 0.85f, 1.0f), new Color4(0.3f, 0.32f, 0.38f, 1.0f));
        Casa(cub, new Vector3(7.5f, 0.0f, -7.0f), -15.0f, 4.0f, 3.0f, 3.0f,
             new Color4(0.9f, 0.7f, 0.6f, 1.0f), new Color4(0.5f, 0.25f, 0.2f, 1.0f));
        Casa(cub, new Vector3(-10.5f, 0.0f, 1.5f), 90.0f, 4.5f, 3.4f, 3.0f,
             new Color4(0.7f, 0.75f, 0.65f, 1.0f), new Color4(0.35f, 0.3f, 0.28f, 1.0f));
        Casa(cub, new Vector3(10.5f, 0.0f, 1.5f), -90.0f, 4.5f, 3.0f, 3.0f,
             new Color4(0.85f, 0.82f, 0.75f, 1.0f), new Color4(0.45f, 0.2f, 0.2f, 1.0f));

        Banca(cub, new Vector3(-2.2f, 0.0f, 5.0f));
        Banca(cub, new Vector3(2.2f, 0.0f, 5.0f));

        Copac(cilindru, sfera, new Vector3(-7.0f, 0.0f, 5.0f));
        Copac(cilindru, sfera, new Vector3(7.0f, 0.0f, 5.0f));

        // felinarele, cate unul in fiecare colt al piatetei
        Vector2[] colturi = { new(-4.5f, 3.2f), new(4.5f, 3.2f), new(4.5f, -3.8f), new(-4.5f, -3.8f) };
        for (int i = 0; i < NrFelinare; i++)
        {
            Felinar(i, cilindru, cub, bec, colturi[i]);
            _putere[i] = Tween.Float(1.0f, 1.0f, DurataFelinar, Easing.EaseInOut);
            _asteptare[i] = -1.0f;
        }

        _lanterna = Tween.Float(0.0f, 0.0f, 0.4f, Easing.EaseInOut);

        TrimiteLuminile();
    }

    // --- Constructia scenei ---------------------------------------------------------------

    private SceneObject Parte(string nume, Mesh mesh, SceneObject? parinte, Vector3 pozitie, Vector3 scara,
                              Color4 culoare, Material? material = null)
    {
        SceneObject obj = AddObject(nume, mesh, parinte);
        obj.Material = material ?? _noapte;
        obj.Transform.Position = pozitie;
        obj.Transform.Scale = scara;
        obj.Tint = culoare;
        return obj;
    }

    private void ConstruiesteFantana(Mesh cilindru, Mesh tor, Mesh sfera)
    {
        var piatra = new Color4(0.7f, 0.7f, 0.72f, 1.0f);
        Parte("fantana - baza", cilindru, null, new Vector3(0.0f, 0.3f, 0.0f), new Vector3(3.0f, 0.6f, 3.0f), piatra);
        Parte("fantana - margine", tor, null, new Vector3(0.0f, 0.6f, 0.0f), new Vector3(1.45f), piatra);
        Parte("fantana - apa", cilindru, null, new Vector3(0.0f, 0.62f, 0.0f), new Vector3(2.7f, 0.04f, 2.7f),
              new Color4(0.15f, 0.3f, 0.5f, 1.0f));
        Parte("fantana - coloana", cilindru, null, new Vector3(0.0f, 1.2f, 0.0f), new Vector3(0.35f, 1.3f, 0.35f), piatra);
        Parte("fantana - bila", sfera, null, new Vector3(0.0f, 1.95f, 0.0f), new Vector3(0.3f), piatra);
    }

    private void Casa(Mesh cub, Vector3 pozitie, float unghiY, float latime, float inaltime, float adancime,
                      Color4 perete, Color4 acoperis)
    {
        // pivotul casei; fata casei e spre +Z local
        SceneObject casa = AddObject("casa", null);
        casa.Transform.Position = pozitie;
        casa.Transform.Rotation = new Vector3(0.0f, unghiY, 0.0f);

        Parte("perete", cub, casa, new Vector3(0.0f, inaltime / 2, 0.0f), new Vector3(latime, inaltime, adancime), perete);

        // acoperisul: un cub rotit cu 45 de grade pe Z, jumatate intra in casa
        float r = (latime + 0.4f) / MathF.Sqrt(2.0f);
        SceneObject top = Parte("acoperis", cub, casa, new Vector3(0.0f, inaltime, 0.0f),
                                new Vector3(r, r, adancime + 0.3f), acoperis);
        top.Transform.Rotation = new Vector3(0.0f, 0.0f, 45.0f);

        float fata = adancime / 2 + 0.03f;
        Parte("usa", cub, casa, new Vector3(0.0f, 0.7f, fata), new Vector3(0.8f, 1.4f, 0.06f),
              new Color4(0.35f, 0.22f, 0.12f, 1.0f));

        // ferestrele sunt luminate din interior: desenate fara lumina (shaderul de baza)
        foreach (float x in new[] { -latime / 3, latime / 3 })
        {
            SceneObject geam = Parte("fereastra", cub, casa, new Vector3(x, inaltime * 0.55f, fata),
                                     new Vector3(0.65f, 0.75f, 0.05f), new Color4(1.0f, 0.8f, 0.45f, 1.0f), Basic);
            geam.ShowNormals = false;
        }
    }

    private void Banca(Mesh cub, Vector3 pozitie)
    {
        var lemn = new Color4(0.5f, 0.33f, 0.2f, 1.0f);
        Parte("banca - sezut", cub, null, pozitie + new Vector3(0.0f, 0.45f, 0.0f), new Vector3(1.8f, 0.1f, 0.5f), lemn);
        Parte("banca - spatar", cub, null, pozitie + new Vector3(0.0f, 0.8f, 0.22f), new Vector3(1.8f, 0.5f, 0.08f), lemn);
        foreach (float x in new[] { -0.75f, 0.75f })
        {
            Parte("banca - picior", cub, null, pozitie + new Vector3(x, 0.2f, 0.0f), new Vector3(0.1f, 0.4f, 0.45f),
                  new Color4(0.2f, 0.2f, 0.22f, 1.0f));
        }
    }

    private void Copac(Mesh cilindru, Mesh sfera, Vector3 pozitie)
    {
        Parte("trunchi", cilindru, null, pozitie + new Vector3(0.0f, 0.8f, 0.0f), new Vector3(0.35f, 1.6f, 0.35f),
              new Color4(0.4f, 0.28f, 0.18f, 1.0f));
        Parte("coroana", sfera, null, pozitie + new Vector3(0.0f, 2.3f, 0.0f), new Vector3(1.1f, 1.4f, 1.1f),
              new Color4(0.2f, 0.42f, 0.22f, 1.0f));
    }

    private void Felinar(int i, Mesh cilindru, Mesh cub, Mesh bec, Vector2 loc)
    {
        var metal = new Color4(0.18f, 0.2f, 0.22f, 1.0f);
        Parte("felinar - baza", cilindru, null, new Vector3(loc.X, 0.15f, loc.Y), new Vector3(0.4f, 0.3f, 0.4f), metal);
        Parte("felinar - stalp", cilindru, null, new Vector3(loc.X, 1.5f, loc.Y), new Vector3(0.14f, 3.0f, 0.14f), metal);
        Parte("felinar - capac", cub, null, new Vector3(loc.X, InaltimeBec + 0.24f, loc.Y), new Vector3(0.4f, 0.08f, 0.4f), metal);

        _pozFelinare[i] = new Vector3(loc.X, InaltimeBec, loc.Y);
        _becuri[i] = AddObject($"bec {i + 1}", bec, Basic);
        _becuri[i].Transform.Position = _pozFelinare[i];
        _becuri[i].ShowNormals = false;
    }

    // --- Actualizarea ----------------------------------------------------------------------

    public override void Update(float dt, Input input)
    {
        base.Update(dt, input);
        _timp += dt;

        if (input.WasPressed(ToggleLamps))
        {
            _felinareAprinse = !_felinareAprinse;
            for (int i = 0; i < NrFelinare; i++)
            {
                _asteptare[i] = i * PauzaIntreFelinare;   // pornesc pe rand
            }
            ConsolePanel.PrintMessage(_felinareAprinse ? "felinarele se aprind" : "felinarele se sting");
        }

        for (int i = 0; i < NrFelinare; i++)
        {
            if (_asteptare[i] >= 0.0f)
            {
                _asteptare[i] -= dt;
                if (_asteptare[i] < 0.0f)
                {
                    _putere[i].GoTo(_felinareAprinse ? 1.0f : 0.0f, DurataFelinar);
                }
            }
            _putere[i].Update(dt);
        }

        if (input.WasPressed(ToggleSpot))
        {
            _lanternaPornita = !_lanternaPornita;
            _lanterna.GoTo(_lanternaPornita ? 1.0f : 0.0f, 0.4f);
        }
        _lanterna.Update(dt);

        TrimiteLuminile();
    }

    private float PutereFelinar(int i)
    {
        // bonus: palpaire usoara, fiecare felinar in alt ritm
        float palpaire = 1.0f + 0.07f * MathF.Sin(_timp * (6.0f + 2.3f * i) + i) * MathF.Sin(_timp * (1.7f + 0.6f * i));
        return _putere[i].Scalar * palpaire;
    }

    private void TrimiteLuminile()
    {
        for (int i = 0; i < NrFelinare; i++)
        {
            float p = PutereFelinar(i);
            _noapte.Uniforms.Set($"uLampPos[{i}]", _pozFelinare[i]);
            _noapte.Uniforms.Set($"uLampPower[{i}]", p);

            // becul e mai luminos cand felinarul e aprins
            float l = 0.2f + 0.8f * p;
            _becuri[i].Tint = new Color4(CuloareFelinar.X * l, CuloareFelinar.Y * l, CuloareFelinar.Z * l, 1.0f);
        }

        _noapte.Uniforms.Set("uSpotPos", Camera.Position);
        _noapte.Uniforms.Set("uSpotDir", Camera.Target - Camera.Position);
        _noapte.Uniforms.Set("uSpotPower", _lanterna.Scalar);
    }

    public override IEnumerable<string> Describe()
    {
        yield return $"Obiecte        : {Objects.Count}   materiale: {Materials.Count}";
        yield return $"Luna           : directia ({DirectieLuna.X:0.00}, {DirectieLuna.Y:0.00}, {DirectieLuna.Z:0.00}), " +
                     $"intensitate {_noapte.Uniforms.Get<float>("uMoonStrength"):0.00}";
        for (int i = 0; i < NrFelinare; i++)
        {
            Vector3 p = _pozFelinare[i];
            yield return $"Felinar {i + 1}      : ({p.X:0.0}, {p.Y:0.0}, {p.Z:0.0}), putere {PutereFelinar(i):0.00}";
        }
        yield return $"Lanterna       : {(_lanternaPornita ? "pornita" : "oprita")}, putere {_lanterna.Scalar:0.00}, " +
                     $"unghi {_noapte.Uniforms.Get<float>("uSpotAngle"):0} grd";
    }
}
