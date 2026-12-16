using UnityEditor;
using UnityEngine;

namespace TrashEmpire
{
    public partial class DistrictBuilder
    {
        // Ellipsoids share ring vertices, keeping the rounded silhouette inexpensive.
        void Person(int c)
        {
            const int navy = 0x21324e, ink = 0x241d29, jeans = 0x32629b, shoe = 0x673d33;
            bool player = c != teal;
            int hair = player ? 0x562e24 : 0x302330, skin = player ? 0xffb578 : 0xe59962;
            int trim = player ? 0xffc52c : 0x81eee0;
            var pivot = P(0, 1.54f, 0);
            var tilt = Quaternion.Euler(-15, 0, 0);
            bool head = false;
            // The opaque district shader leaves vertex alpha free for rigid bone IDs.
            byte bone = 0;
            void Oval(int color, float x, float y, float z, float w, float h, float d, int sides = 8, float angle = 0)
            {
                var rgb = new Color((color >> 16) / 255f, ((color >> 8) & 255) / 255f, (color & 255) / 255f);
                Color32 tint = QualitySettings.activeColorSpace == ColorSpace.Linear ? rgb.linear : rgb;
                tint.a = bone;
                int start = v.Count, rows = sides / 2;
                var spin = Quaternion.Euler(0, 0, angle);
                void Vertex(Vector3 offset)
                {
                    var p = P(x, y, z) + spin * offset;
                    v.Add(head ? pivot + tilt * (p - pivot) : p);
                    colors.Add(tint);
                }
                Vertex(Vector3.down * h);
                for (int j = 1; j < rows; j++)
                {
                    float a = Mathf.PI * j / rows;
                    for (int i = 0; i < sides; i++)
                    {
                        float b = 2 * Mathf.PI * i / sides;
                        Vertex(P(w * Mathf.Sin(a) * Mathf.Sin(b), -h * Mathf.Cos(a), d * Mathf.Sin(a) * Mathf.Cos(b)));
                    }
                }
                int end = v.Count;
                Vertex(Vector3.up * h);
                void Tri(int a, int b, int e) { indices.Add(a); indices.Add(b); indices.Add(e); }
                for (int i = 0; i < sides; i++)
                {
                    int a = start + 1 + i, b = start + 1 + (i + 1) % sides;
                    Tri(start, b, a);
                    for (int j = 1; j < rows - 1; j++, a += sides, b += sides)
                    {
                        Tri(a, b, b + sides); Tri(a, b + sides, a + sides);
                    }
                    Tri(end, a, b);
                }
            }

            Oval(navy, 0, .86f, 0, .342f, .42f, .245f, 12);
            Oval(jeans, 0, .57f, 0, .31f, .18f, .22f);
            Oval(navy, 0, .65f, 0, .35f, .08f, .24f);
            B(gold, 0, .615f, .244f, .135f, .09f, .036f);
            Oval(navy, 0, .91f, -.29f, .356f, .375f, .226f);
            Oval(c, 0, .91f, -.39f, .315f, .32f, .172f);
            Oval(trim, 0, 1.06f, -.48f, .28f, .115f, .093f);
            Oval(navy, 0, .835f, -.507f, .23f, .105f, .058f);
            foreach (int s in new[] { -1, 1 })
            {
                bone = (byte)(s < 0 ? 1 : 2);
                float step = 0;
                Oval(jeans, s * .165f, .385f, step, .158f, .299f, .16f, 8, s * 6);
                Oval(navy, s * .19f, .075f, .068f + step, .18f, .075f, .257f);
                Oval(shoe, s * .19f, .152f, .06f + step, .178f, .137f, .24f);
                Oval(0xb7713e, s * .19f, .214f, step, .174f, .068f, .169f);
                bone = 0;
                Oval(c, s * .187f, .942f, .055f, .17f, .332f, .223f, 10, -s * 9);
                Oval(ivory, s * .186f, .841f, .075f, .174f, .052f, .227f);
                bone = (byte)(s < 0 ? 3 : 4);
                Oval(navy, s * .358f, 1.042f, 0, .135f, .169f, .152f, 8, s * 18);
                Oval(skin, s * .424f, .893f, .045f, .104f, .19f, .116f, 8, s * 16);
                Oval(trim, s * .445f, .795f, .09f, .122f, .066f, .134f);
                Oval(navy, s * .45f, .712f, .139f, .132f, .146f, .14f);
                Oval(dark, s * .374f, .733f, .227f, .071f, .082f, .073f, 6);
            }
            head = true;
            bone = 5;
            Oval(hair, 0, 1.56f, -.075f, .458f, .435f, .414f, 12);
            Oval(skin, 0, 1.51f, .055f, .435f, .396f, .405f, 16);
            foreach (int s in new[] { -1, 1 })
            {
                Oval(skin, s * .418f, 1.475f, 0, .101f, .128f, .093f);
                Oval(hair, s * .375f, 1.643f, .151f, .082f, .149f, .121f, 8, s * 15);
                Oval(ink, s * .164f, 1.515f, .43f, .048f, .084f, .029f, 10);
                Oval(ivory, s * .164f - .009f, 1.548f, .457f, .015f, .021f, .011f, 6);
                Oval(hair, s * .167f, 1.643f, .391f, .078f, .021f, .023f, 8, -s * 9);
                Oval(0xef8860, s * .257f, 1.424f, .365f, .053f, .023f, .019f);
                Oval(hair, s * .044f, 1.354f, .422f, .052f, .012f, .013f, 8, s * 15);
            }
            Oval(skin, 0, 1.435f, .45f, .048f, .04f, .042f);
            Oval(c, 0, 1.799f, -.035f, .495f, .332f, .472f, 16);
            Oval(c, 0, 1.756f, .381f, .448f, .057f, .337f, 14);
            Oval(trim, 0, 2.124f, -.035f, .066f, .038f, .066f);
            Oval(ivory, 0, 1.91f, .415f, .116f, .094f, .031f, 10);
            Oval(c, 0, 1.912f, .444f, .055f, .05f, .009f);
        }

        [MenuItem("Trash Empire/Update character meshes")]
        static void UpdateCharacters()
        {
            foreach (var name in new[] { "Collector", "Assistant" })
            {
                var builder = new DistrictBuilder();
                builder.Person(name == "Collector" ? 0xff7615 : teal);
                var mesh = AssetDatabase.LoadAssetAtPath<Mesh>(Dir + "Art/Meshes/City/" + name + ".asset");
                Undo.RecordObject(mesh, "Update " + name);
                mesh.Clear();
                mesh.SetVertices(builder.v);
                mesh.SetColors(builder.colors);
                mesh.SetTriangles(builder.indices, 0);
                mesh.RecalculateNormals();
                EditorUtility.SetDirty(mesh);
            }
            AssetDatabase.SaveAssets();
        }
    }
}
