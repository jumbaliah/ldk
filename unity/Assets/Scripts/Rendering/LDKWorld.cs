using System.Collections.Generic;
using UnityEngine;

namespace LDK
{
    public sealed class LDKObstacle : MonoBehaviour { }

    public sealed class LDKWorld : MonoBehaviour
    {
        private const int ChunkLength = 80;
        private const int Width = 82;
        private const int StepsX = 28;
        private const int StepsZ = 28;
        private readonly Dictionary<int, GameObject> chunks = new Dictionary<int, GameObject>();
        private readonly List<int> remove = new List<int>();
        private Material groundMat;
        private Material trunkMat;
        private Material foliageMat;
        private Material rockMat;
        private Material accentMat;
        private Material pathMat;
        private Material waterMat, sandMat, wallMat, roofMat, windowMat, flagMat, teeMat, cloudMat, ridgeMat;
        private static Mesh coneMesh;
        private Transform sceneryRoot;
        private Transform horizonPlane;
        private Material horizonMaterial;
        private int worldIndex;
        private int lastCenter = int.MinValue;
        public int LoadedChunks { get { return chunks.Count; } }
        public int WorldIndex { get { return worldIndex; } }
        public Color Sky { get { return WorldSky(worldIndex); } }

        public void Setup(int index)
        {
            worldIndex = Mathf.Clamp(index, 0, 8);
            foreach (GameObject obj in chunks.Values) DisposeChunk(obj);
            chunks.Clear();
            lastCenter = int.MinValue;
            if (groundMat != null) Destroy(groundMat);
            if (trunkMat != null) Destroy(trunkMat);
            if (foliageMat != null) Destroy(foliageMat);
            if (rockMat != null) Destroy(rockMat);
            if (accentMat != null) Destroy(accentMat);
            if (pathMat != null) Destroy(pathMat);
            if(waterMat!=null)Destroy(waterMat);
            if(sandMat!=null)Destroy(sandMat);
            if(wallMat!=null)Destroy(wallMat);
            if(roofMat!=null)Destroy(roofMat);
            if(windowMat!=null)Destroy(windowMat);
            if(flagMat!=null)Destroy(flagMat);
            if(teeMat!=null)Destroy(teeMat);
            if(cloudMat!=null)Destroy(cloudMat);
            if(ridgeMat!=null)Destroy(ridgeMat);
            if(horizonMaterial!=null)Destroy(horizonMaterial);
            if(horizonPlane!=null)Destroy(horizonPlane.gameObject);
            Shader vertex = Shader.Find("LDK/VertexTerrain");
            if (vertex == null) vertex = Shader.Find("Standard");
            groundMat = new Material(vertex);
            groundMat.enableInstancing=true;
            trunkMat = MaterialFor(new Color(.42f, .28f, .19f));
            foliageMat = MaterialFor(WorldTree(worldIndex));
            rockMat = MaterialFor(worldIndex == 2 || worldIndex == 7 ? new Color(.65f, .42f, .29f) : new Color(.49f, .51f, .55f));
            accentMat = MaterialFor(worldIndex == 8 ? new Color(.75f, .49f, 1f) : new Color(.96f, .83f, .27f));
            pathMat = MaterialFor(new Color(.68f, .68f, .62f));
            waterMat=MaterialFor(new Color(.095f,.57f,.78f));
            sandMat=MaterialFor(new Color(.95f,.80f,.52f));
            wallMat=MaterialFor(new Color(.96f,.87f,.72f));
            roofMat=MaterialFor(new Color(.17f,.35f,.39f));
            windowMat=MaterialFor(new Color(.20f,.48f,.68f));
            flagMat=MaterialFor(new Color(1f,.73f,.17f));
            teeMat=MaterialFor(new Color(.21f,.73f,.38f));
            cloudMat=MaterialFor(new Color(.97f,.98f,.98f));
            ridgeMat=MaterialFor(worldIndex==2||worldIndex==7?new Color(.67f,.40f,.28f):new Color(.48f,.61f,.59f));
            horizonMaterial=MaterialFor(WorldGrass(worldIndex)*.75f);
            GameObject horizon=GameObject.CreatePrimitive(PrimitiveType.Plane);
            horizon.name="Mobile low-cost distant ground backdrop";
            horizon.transform.SetParent(transform,false);
            horizon.transform.localScale=new Vector3(140f,1f,140f);
            horizonPlane=horizon.transform;
            horizon.GetComponent<Renderer>().sharedMaterial=horizonMaterial;
            horizon.GetComponent<Renderer>().shadowCastingMode=UnityEngine.Rendering.ShadowCastingMode.Off;
            Collider horizonCollider=horizon.GetComponent<Collider>();
            if(horizonCollider!=null)Destroy(horizonCollider);
            RenderSettings.fog = true;
            RenderSettings.fogColor = Sky;
            RenderSettings.fogMode = FogMode.Linear;
            RenderSettings.fogStartDistance = 210f;
            RenderSettings.fogEndDistance = 620f;
            RenderSettings.ambientLight = new Color(.78f, .81f, .84f);
            UpdateNear(0f);
        }
        private static Material MaterialFor(Color color)
        {
            Shader shader = Shader.Find("Standard");
            if (shader == null) shader = Shader.Find("Legacy Shaders/Diffuse");
            Material mat = new Material(shader);
            mat.color = color;
            mat.enableInstancing=true;
            return mat;
        }
        public static Color WorldSky(int world)
        {
            Color[] skies = {
                new Color(.45f,.77f,.98f),new Color(.55f,.81f,.98f),new Color(.97f,.68f,.44f),
                new Color(.57f,.74f,.95f),new Color(.41f,.76f,.90f),new Color(.36f,.80f,.79f),
                new Color(.71f,.84f,.97f),new Color(.23f,.29f,.49f),new Color(.16f,.20f,.39f)
            };
            return skies[Mathf.Clamp(world, 0, 8)];
        }
        private static Color WorldGrass(int world)
        {
            Color[] grass = {
                new Color(.40f,.79f,.40f),new Color(.51f,.80f,.44f),new Color(.74f,.60f,.36f),
                new Color(.38f,.66f,.47f),new Color(.35f,.75f,.51f),new Color(.22f,.76f,.56f),
                new Color(.47f,.66f,.50f),new Color(.48f,.47f,.43f),new Color(.27f,.59f,.56f)
            };
            return grass[Mathf.Clamp(world, 0, 8)];
        }
        private static Color WorldTree(int world)
        {
            return world == 2 ? new Color(.21f,.49f,.38f) : world == 8 ? new Color(.57f,.32f,.85f) :
                world == 6 ? new Color(.29f,.46f,.40f) : new Color(.14f,.51f,.33f);
        }
        public void UpdateNear(float z)
        {
            if(horizonPlane!=null)horizonPlane.position=new Vector3(0f,-4.5f,z+260f);
            int center = Mathf.Max(0, Mathf.FloorToInt(z / ChunkLength));
            if (center == lastCenter) return;
            lastCenter = center;
            for (int i = Mathf.Max(0, center - 1); i <= center + 6; i++)
                if (!chunks.ContainsKey(i)) chunks[i] = BuildChunk(i);
            remove.Clear();
            foreach (int key in chunks.Keys) if (key < center - 1 || key > center + 6) remove.Add(key);
            foreach (int key in remove) { DisposeChunk(chunks[key]); chunks.Remove(key); }
        }
        private GameObject BuildChunk(int index)
        {
            GameObject root = new GameObject("WorldChunk_" + index);
            root.transform.SetParent(transform, false);
            GameObject terrain = new GameObject("Terrain");
            terrain.transform.SetParent(root.transform, false);
            MeshFilter filter = terrain.AddComponent<MeshFilter>();
            MeshRenderer renderer = terrain.AddComponent<MeshRenderer>();
            renderer.sharedMaterial = groundMat;
            filter.sharedMesh = BuildTerrainMesh(index);
            AddDetails(root.transform, index);
            return root;
        }
        private Mesh BuildTerrainMesh(int index)
        {
            int count = (StepsX + 1) * (StepsZ + 1);
            Vector3[] verts = new Vector3[count];
            Color[] colors = new Color[count];
            Vector2[] uvs = new Vector2[count];
            int[] tris = new int[StepsX * StepsZ * 6];
            Color grass = WorldGrass(worldIndex);
            for (int z = 0; z <= StepsZ; z++)
                for (int x = 0; x <= StepsX; x++)
                {
                    float wx = (x / (float)StepsX * 2f - 1f) * Width;
                    float wz = index * ChunkLength + z / (float)StepsZ * ChunkLength;
                    int i = z * (StepsX + 1) + x;
                    verts[i] = new Vector3(wx, LDKTerrainMath.Height(wx, wz, worldIndex), wz);
                    TerrainSurface surface = LDKTerrainMath.Surface(wx, wz, worldIndex);
                    switch (surface)
                    {
                        case TerrainSurface.Water: colors[i]=new Color(.13f,.59f,.79f); break;
                        case TerrainSurface.CartPath: colors[i] = new Color(.68f,.66f,.59f); break;
                        case TerrainSurface.Rough: colors[i] = grass * .72f; break;
                        case TerrainSurface.Sand: colors[i] = new Color(.92f,.78f,.52f); break;
                        case TerrainSurface.Hardpan: colors[i] = grass; break;
                        default:
                            float stripe = Mathf.Repeat(wz, 22f) < 11f ? 1f : .87f;
                            colors[i] = grass * stripe;
                            break;
                    }
                    uvs[i] = new Vector2(x / (float)StepsX, z / (float)StepsZ);
                }
            int ti = 0;
            for (int z = 0; z < StepsZ; z++)
                for (int x = 0; x < StepsX; x++)
                {
                    int a = z * (StepsX + 1) + x;
                    int b = a + 1;
                    int c = a + StepsX + 1;
                    int d = c + 1;
                    tris[ti++] = a; tris[ti++] = c; tris[ti++] = b;
                    tris[ti++] = b; tris[ti++] = c; tris[ti++] = d;
                }
            Mesh mesh = new Mesh();
            mesh.name = "LDK terrain chunk " + index;
            mesh.vertices = verts;
            mesh.colors = colors;
            mesh.uv = uvs;
            mesh.triangles = tris;
            mesh.RecalculateNormals();
            mesh.RecalculateBounds();
            return mesh;
        }
        private void AddDetails(Transform parent, int chunk)
        {
            // Stable deterministic decorations. Trunks, boulders and structures carry real colliders.
            for (int i = 0; i < 8; i++)
            {
                float zz = chunk * ChunkLength + 7f + i * 9.0f;
                float side = LDKTerrainMath.Hash01(chunk, i, worldIndex) > .5f ? 1f : -1f;
                float xx = side * (17f + LDKTerrainMath.Hash01(i, chunk, worldIndex) * 38f);
                float yy = LDKTerrainMath.Height(xx, zz, worldIndex);
                if (worldIndex == 2 || worldIndex == 7)
                    AddRock(parent, new Vector3(xx, yy, zz), i % 2 == 0 ? 2.6f : 1.9f);
                else AddTree(parent, new Vector3(xx, yy, zz), 1.0f + LDKTerrainMath.Hash01(chunk + 4, i + 1, worldIndex));
            }
            if (chunk > 0 && chunk % 3 == 1)
            {
                float zz = chunk * ChunkLength + 32f;
                float xx = (chunk % 2 == 0 ? -1f : 1f) * 6.9f;
                float yy = LDKTerrainMath.Height(xx, zz, worldIndex);
                AddRock(parent, new Vector3(xx, yy, zz), worldIndex == 8 ? 2.6f : 1.8f);
            }
            // Original golf landmarks: deliberately sparse, readable and inexpensive.
            if(chunk%2==0)AddDistantScenery(parent,chunk);
            if(chunk==0)AddTeeStage(parent);
            if(chunk % 2==0)AddDistanceMarker(parent,chunk);
            if(chunk==1||chunk%5==3)AddFlagGreen(parent,chunk);
            if(chunk==0||chunk%6==0)AddClubhouse(parent,chunk);
            if(chunk>0&&chunk%4==1)AddGolfCart(parent,chunk);
            if(chunk>=1&&chunk%4==1)AddBunker(parent,chunk);
            AddVisibleCartPaths(parent,chunk);
            if(chunk>=2&&chunk%3==2)AddCountryClubHomes(parent,chunk);
            if(chunk>2&&chunk%5==0)AddLongDriveGate(parent,chunk);
            if(chunk==0)
            {
                AddPrimitive(PrimitiveType.Cylinder, parent, "Tee marker left", new Vector3(-2.5f, .18f, 1), new Vector3(.55f, .35f, .55f), accentMat, false);
                AddPrimitive(PrimitiveType.Cylinder, parent, "Tee marker right", new Vector3(2.5f, .18f, 1), new Vector3(.55f, .35f, .55f), accentMat, false);
            }
        }
        // Golf-native landmarks evolve as a ball travels further. These are original
        // geometry, not borrowed scenery. Solid structures have real obstacle colliders.
        private void AddVisibleCartPaths(Transform parent,int chunk)
        {
            for(int side=-1;side<=1;side+=2)
            {
                float x=side*11.95f;
                for(int i=0;i<4;i++)
                {
                    float z=chunk*ChunkLength+10f+i*20f;
                    float y=LDKTerrainMath.Height(x,z,worldIndex)+.025f;
                    AddPrimitive(PrimitiveType.Cube,parent,"Visible cart path / faster rollout",
                        new Vector3(x,y,z),new Vector3(2.25f,.035f,20.3f),pathMat,false);
                }
            }
        }
        private void AddCountryClubHomes(Transform parent,int chunk)
        {
            for(int side=-1;side<=1;side+=2)
            {
                float x=side*(39f+LDKTerrainMath.Hash01(chunk,side,worldIndex)*7f);
                float z=chunk*ChunkLength+42f+(side<0?-12f:11f);
                float y=LDKTerrainMath.Height(x,z,worldIndex);
                GameObject walls=AddPrimitive(PrimitiveType.Cube,parent,"Golf neighborhood home collision",
                    new Vector3(x,y+3.25f,z),new Vector3(9.8f,6.5f,9.5f),wallMat,true);
                walls.AddComponent<LDKObstacle>();
                AddPrimitive(PrimitiveType.Cube,parent,"Neighborhood roof",
                    new Vector3(x,y+7.0f,z),new Vector3(11.5f,1.0f,11f),roofMat,false);
                AddPrimitive(PrimitiveType.Cube,parent,"Window facing course",
                    new Vector3(x,y+4.0f,z-4.79f),new Vector3(2.4f,2.5f,.10f),windowMat,false);
                AddPrimitive(PrimitiveType.Cube,parent,"Garden fence",
                    new Vector3(x-side*8f,y+.6f,z+2f),new Vector3(.20f,1.2f,9f),wallMat,false);
            }
        }
        private void AddLongDriveGate(Transform parent,int chunk)
        {
            float z=chunk*ChunkLength+24f;
            float left=-13.6f,right=13.6f;
            float y=LDKTerrainMath.Height(0f,z,worldIndex);
            AddPrimitive(PrimitiveType.Cube,parent,"Distance achievement arch",new Vector3(0f,y+10.2f,z),
                new Vector3(28f,1.0f,1.1f),accentMat,false);
            foreach(float x in new[]{left,right})
            {
                float py=LDKTerrainMath.Height(x,z,worldIndex);
                GameObject p=AddPrimitive(PrimitiveType.Cube,parent,"Gate collision pillar",
                    new Vector3(x,py+5.2f,z),new Vector3(.85f,10.4f,.90f),roofMat,true);
                p.AddComponent<LDKObstacle>();
            }
            GameObject lettering=new GameObject("Distance achievement label");
            lettering.transform.SetParent(parent,false);
            lettering.transform.position=new Vector3(-6.7f,y+9.4f,z-.74f);
            TextMesh text=lettering.AddComponent<TextMesh>();
            text.text=(chunk*ChunkLength*LDKRules.YardsPerUnit).ToString("N0")+" YD";
            text.anchor=TextAnchor.MiddleLeft;text.fontSize=52;text.characterSize=.38f;
            text.color=new Color(.12f,.22f,.28f);
        }

        private void AddDistantScenery(Transform parent,int chunk)
        {
            float z=chunk*ChunkLength+66f;
            for(int side=-1;side<=1;side+=2)
            {
                float x=side*(107f+LDKTerrainMath.Hash01(chunk,side,worldIndex)*25f);
                float y=LDKTerrainMath.Height(x,z,worldIndex);
                float height=worldIndex==2||worldIndex==6||worldIndex==7?50f:25f;
                AddPrimitive(PrimitiveType.Sphere,parent,"Distant course ridge",new Vector3(x,y+height*.25f,z),
                    new Vector3(80f,height,105f),ridgeMat,false);
            }
            if(worldIndex!=2&&worldIndex!=7)
            {
                float x=(chunk%4==0?-1f:1f)*33f;
                AddPrimitive(PrimitiveType.Sphere,parent,"Soft cloud silhouette",new Vector3(x,72f,z+34f),
                    new Vector3(32f,7.8f,12f),cloudMat,false);
                AddPrimitive(PrimitiveType.Sphere,parent,"Cloud highlight",new Vector3(x+8f,76f,z+34f),
                    new Vector3(18f,8f,13f),cloudMat,false);
            }
        }

        private void AddTeeStage(Transform parent)
        {
            AddPrimitive(PrimitiveType.Cube,parent,"Teeing deck",new Vector3(0f,-.045f,-2.6f),new Vector3(8f,.10f,8f),teeMat,false);
            AddPrimitive(PrimitiveType.Cylinder,parent,"Tee peg",new Vector3(0f,.08f,0f),new Vector3(.12f,.21f,.12f),wallMat,false);
        }
        private void AddBunker(Transform parent,int chunk)
        {
            float x=chunk%2==0?-7f:7f;
            float z=-1f;
            for(int offset=6;offset<ChunkLength-7;offset++)
            {
                float candidate=chunk*ChunkLength+offset;
                if(LDKTerrainMath.Surface(x,candidate,worldIndex)==TerrainSurface.Sand)
                {z=candidate;break;}
            }
            if(z<0f)return;
            float y=LDKTerrainMath.Height(x,z,worldIndex);
            AddPrimitive(PrimitiveType.Sphere,parent,"Visible sand bunker",new Vector3(x,y+.04f,z),new Vector3(9f,.09f,5f),sandMat,false);
            AddPrimitive(PrimitiveType.Sphere,parent,"Bunker ridge",new Vector3(x-1.1f,y+.055f,z-2.4f),new Vector3(7f,.13f,.55f),groundMat,false);
        }
        private void AddDistanceMarker(Transform parent,int chunk)
        {
            float z=chunk*ChunkLength+42f;
            float x=-15.2f;
            float y=LDKTerrainMath.Height(x,z,worldIndex);
            AddPrimitive(PrimitiveType.Cylinder,parent,"Yardage marker post",new Vector3(x,y+1.2f,z),new Vector3(.12f,1.25f,.12f),roofMat,false);
            AddPrimitive(PrimitiveType.Cube,parent,"Yardage marker panel",new Vector3(x,y+2.45f,z),new Vector3(2.5f,1.0f,.15f),wallMat,false);
            GameObject letters=new GameObject("Distance landmark label");letters.transform.SetParent(parent,false);
            letters.transform.position=new Vector3(x-1.03f,y+2.47f,z-.095f);
            TextMesh text=letters.AddComponent<TextMesh>();
            text.text=Mathf.RoundToInt(z*LDKRules.YardsPerUnit/100f)*100+" YD";
            text.fontSize=48;text.characterSize=.27f;text.anchor=TextAnchor.MiddleLeft;text.color=new Color(.10f,.23f,.28f);
        }
        private void AddFlagGreen(Transform parent,int chunk)
        {
            float z=chunk*ChunkLength+60f;
            float x=3.5f+(chunk%2==0?2f:-2f);
            float y=LDKTerrainMath.Height(x,z,worldIndex);
            AddPrimitive(PrimitiveType.Cylinder,parent,"Green putting surface",new Vector3(x,y+.03f,z),new Vector3(6f,.045f,8f),teeMat,false);
            AddPrimitive(PrimitiveType.Cylinder,parent,"Pin flag pole",new Vector3(x,y+2.1f,z),new Vector3(.055f,2.2f,.055f),wallMat,false);
            AddPrimitive(PrimitiveType.Cube,parent,"Pin flag",new Vector3(x+.65f,y+3.78f,z),new Vector3(1.3f,.68f,.05f),flagMat,false);
        }
        private void AddClubhouse(Transform parent,int chunk)
        {
            float z=chunk*ChunkLength+58f;
            float x=-42f;
            float y=LDKTerrainMath.Height(x,z,worldIndex);
            AddPrimitive(PrimitiveType.Cube,parent,"Clubhouse walls",new Vector3(x,y+4f,z),new Vector3(15f,8f,11f),wallMat,true).AddComponent<LDKObstacle>();
            AddPrimitive(PrimitiveType.Cube,parent,"Clubhouse roof",new Vector3(x,y+8.3f,z),new Vector3(17f,.9f,13f),roofMat,false);
            for(int i=0;i<3;i++)
                AddPrimitive(PrimitiveType.Cube,parent,"Clubhouse windows",new Vector3(x-4.6f+i*4.6f,y+4.6f,z-5.56f),new Vector3(2.4f,2.2f,.1f),windowMat,false);
            AddPrimitive(PrimitiveType.Cube,parent,"Clubhouse porch",new Vector3(x,y+.22f,z-7f),new Vector3(13f,.5f,5f),pathMat,false);
        }
        private void AddGolfCart(Transform parent,int chunk)
        {
            float z=chunk*ChunkLength+16f;
            float x=20f;
            float y=LDKTerrainMath.Height(x,z,worldIndex);
            Transform body=new GameObject("Golf cart landmark").transform;
            body.SetParent(parent,false);body.position=new Vector3(x,y+.65f,z);
            AddPrimitive(PrimitiveType.Cube,body,"Cart body",Vector3.zero,new Vector3(2.8f,.75f,3.2f),wallMat,true).AddComponent<LDKObstacle>();
            AddPrimitive(PrimitiveType.Cube,body,"Cart roof",new Vector3(0f,2.0f,0f),new Vector3(3f,.23f,3.6f),roofMat,false);
            foreach(float side in new[]{-1f,1f})
            {
                AddPrimitive(PrimitiveType.Cylinder,body,"Roof strut",new Vector3(side*1.1f,1f,-1f),new Vector3(.12f,1f,.12f),roofMat,false);
                foreach(float front in new[]{-1f,1f})
                    AddPrimitive(PrimitiveType.Cylinder,body,"Wheel",new Vector3(side*1.4f,-.30f,front*1.1f),new Vector3(.52f,.20f,.52f),roofMat,false);
            }
        }

        private void AddRock(Transform parent, Vector3 pos, float scale)
        {
            GameObject rock = AddPrimitive(PrimitiveType.Sphere, parent, "Rock collision", pos + Vector3.up * scale * .5f,
                new Vector3(scale, scale * .86f, scale * .9f), rockMat, true);
            rock.AddComponent<LDKObstacle>();
        }
        private void AddTree(Transform parent, Vector3 pos, float scale)
        {
            GameObject trunk = AddPrimitive(PrimitiveType.Cylinder, parent, "Tree trunk collision", pos + Vector3.up * (1.5f * scale),
                new Vector3(.85f * scale, 1.5f * scale, .85f * scale), trunkMat, true);
            trunk.AddComponent<LDKObstacle>();
            // Layered tapered foliage gives a recognizable golf-course silhouette.
            for(int tier=0;tier<3;tier++)
                AddPrimitive(PrimitiveType.Sphere,parent,"Tree foliage tier",pos+Vector3.up*((3.5f+tier*.90f)*scale),
                    new Vector3((3.8f-tier*.66f)*scale,(2.3f-tier*.20f)*scale,(3.8f-tier*.66f)*scale),foliageMat,false);
        }
        private static GameObject AddPrimitive(PrimitiveType type, Transform parent, string label, Vector3 position, Vector3 scale, Material mat, bool collider)
        {
            GameObject obj = GameObject.CreatePrimitive(type);
            obj.name = label;
            obj.transform.SetParent(parent, false);
            obj.transform.localPosition = position;
            obj.transform.localScale = scale;
            Renderer renderer=obj.GetComponent<Renderer>();
            renderer.sharedMaterial = mat;
            if(!collider)renderer.shadowCastingMode=UnityEngine.Rendering.ShadowCastingMode.Off;
            if (!collider)
            {
                Collider c = obj.GetComponent<Collider>();
                if (c != null) Destroy(c);
            }
            return obj;
        }
        private static void DisposeChunk(GameObject obj)
        {
            if (obj == null) return;
            MeshFilter[] filters = obj.GetComponentsInChildren<MeshFilter>();
            foreach (MeshFilter filter in filters)
            {
                Mesh mesh=filter.sharedMesh;
                // Only runtime-created terrain meshes have this unique name; primitive meshes are shared.
                if(mesh!=null && mesh.name.StartsWith("LDK terrain chunk ")) Destroy(mesh);
            }
            Destroy(obj);
        }
        private void OnDestroy()
        {
            foreach (GameObject obj in chunks.Values) DisposeChunk(obj);
            if(groundMat!=null)Destroy(groundMat);
            if(trunkMat!=null)Destroy(trunkMat);
            if(foliageMat!=null)Destroy(foliageMat);
            if(rockMat!=null)Destroy(rockMat);
            if(accentMat!=null)Destroy(accentMat);
            if(pathMat!=null)Destroy(pathMat);
            if(waterMat!=null)Destroy(waterMat);
            if(sandMat!=null)Destroy(sandMat);
            if(wallMat!=null)Destroy(wallMat);
            if(roofMat!=null)Destroy(roofMat);
            if(windowMat!=null)Destroy(windowMat);
            if(flagMat!=null)Destroy(flagMat);
            if(teeMat!=null)Destroy(teeMat);
            if(cloudMat!=null)Destroy(cloudMat);
            if(ridgeMat!=null)Destroy(ridgeMat);
            if(horizonMaterial!=null)Destroy(horizonMaterial);
            if(horizonPlane!=null)Destroy(horizonPlane.gameObject);
        }
    }
}
