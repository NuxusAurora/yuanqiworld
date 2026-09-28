using System;
using System.Collections.Generic;
using System.IO;
using System.Linq;
using UnityEditor;
using UnityEditor.Build.Reporting;
using UnityEditor.SceneManagement;
using UnityEngine;
using UnityEngine.Rendering;
using UnityEngine.Rendering.Universal;
using YuanQi.StowawayBeach.EarthBuilder;
using YuanQi.StowawayBeach.EarthBuilder.Editor;
using Object = UnityEngine.Object;

namespace YuanQi.StowawayBeach.Editor
{
    public static class BeachLevelBuilder
    {
        const string Root = "Assets/StowawayBeach";
        const string Output = Root + "/Generated";
        const string ScenePath = Output + "/StowawayBeach.unity";
        public const string AdventureScenePath = Output + "/StowawayBeachAdventure.unity";
        static Terrain ground;
        static Transform world;
        static readonly Vector2[] Route = { new(-48,-6),new(-40,7),new(-26,15),new(-7,19),new(13,23),new(32,32),new(48,41),new(64,48) };
        static readonly Dictionary<string,Material> Materials = new();
        static readonly Dictionary<string,GameObject> Models = new();
        static int serial;

        [MenuItem("YuanQi3D/Stowaway Beach/Build Level and Player")]
        public static void Build()
        {
            Generate(); Verify();
            CapturePreviews();
            var path=Path.GetFullPath("../Builds/StowawayBeach/StowawayBeach.exe");
            Directory.CreateDirectory(Path.GetDirectoryName(path));
            var result=BuildPipeline.BuildPlayer(new BuildPlayerOptions { scenes=new[]{ScenePath},locationPathName=path,target=BuildTarget.StandaloneWindows64,options=BuildOptions.None });
            if(result.summary.result!=BuildResult.Succeeded) throw new Exception("Beach build failed: "+result.summary.result);
            foreach(string name in new[]{"YuanQi/Beach/CoastalWater","YuanQi/Beach/MoonSky"})
                if(ShaderUtil.ShaderHasError(Shader.Find(name)))throw new Exception("Shader compilation failed: "+name);
            Debug.Log("STOWAWAY_BEACH_BUILD_PASS "+path);
        }

        static void CapturePreviews()
        {
            string folder=Path.GetFullPath("../Generated/Validation/stowaway-beach/editor");Directory.CreateDirectory(folder);
            var camera=Camera.main;Vector3 old=camera.transform.position;Quaternion rotation=camera.transform.rotation;
            Vector3[] positions={new(-60,9.5f,-24),new(-81,39,-61),new(-56,9,-18),new(23,14,14)};
            Vector3[] targets={new(38,16,20),new(7,9,13),new(-49,6.8f,-14),new(74,18,35)};
            var render=new RenderTexture(1440,900,24);var image=new Texture2D(1440,900,TextureFormat.RGB24,false);
            var oldTarget=camera.targetTexture;var oldActive=RenderTexture.active;
            try
            {
                camera.targetTexture=render;
                for(int i=0;i<positions.Length;i++)
                {camera.transform.position=positions[i];camera.transform.LookAt(targets[i]);camera.Render();RenderTexture.active=render;image.ReadPixels(new Rect(0,0,1440,900),0,0);image.Apply();File.WriteAllBytes(Path.Combine(folder,"view-"+i+".png"),image.EncodeToPNG());}
            }
            finally{camera.targetTexture=oldTarget;RenderTexture.active=oldActive;camera.transform.position=old;camera.transform.rotation=rotation;Object.DestroyImmediate(render);Object.DestroyImmediate(image);}
        }

        [MenuItem("YuanQi3D/Stowaway Beach/Prepare Adventure Scene")]
        public static void PrepareAdventure()
        {
            for(int i=0;i<UnityEngine.SceneManagement.SceneManager.sceneCount;i++)
                if(UnityEngine.SceneManagement.SceneManager.GetSceneAt(i).isDirty)
                    throw new InvalidOperationException("Save open scenes before preparing the adventure.");
            if(!File.Exists(ScenePath)) Generate();
            var scene=EditorSceneManager.OpenScene(ScenePath);
            var explorer=Object.FindFirstObjectByType<BeachExplorer>();
            if(explorer==null)throw new InvalidOperationException("The source beach explorer is missing.");
            var actor=explorer.gameObject;var camera=explorer.view;var spawn=explorer.spawn;
            Object.DestroyImmediate(explorer);
            actor.name="Adventure Player";
            var controller=actor.AddComponent<YuanQi3D.World.WorldPrototypeController>();
            controller.ConfigureArea("第一章 · 偷渡海滩",true,45);
            var adventure=actor.AddComponent<YuanQi3D.World.BeachAdventure>();
            adventure.player=controller;adventure.landing=spawn;
            var arrival=actor.AddComponent<YuanQi3D.World.BeachArrivalSequence>();
            arrival.player=controller;arrival.landing=spawn;arrival.view=camera;arrival.ground=Object.FindFirstObjectByType<Terrain>();
            var boat=Object.FindFirstObjectByType<Terrain>().transform.parent.Find("LandingBoat");
            if(boat==null)throw new InvalidOperationException("Landing boat placement is missing.");
            arrival.boat=boat;adventure.arrival=arrival;
            foreach(var part in boat.GetComponentsInChildren<Transform>(true)) GameObjectUtility.SetStaticEditorFlags(part.gameObject,0);
            Material wood=AssetDatabase.LoadAssetAtPath<Material>(Output+"/WeatheredOak.mat");
            Transform Oar(string name,float side)
            {
                var pivot=new GameObject(name).transform;pivot.SetParent(boat,false);pivot.localPosition=new Vector3(side*.65f,.92f,.25f);
                void Part(string label,Vector3 position,Vector3 scale)
                {
                    var part=GameObject.CreatePrimitive(PrimitiveType.Cube);part.name=label;part.transform.SetParent(pivot,false);
                    part.transform.localPosition=position;part.transform.localScale=scale;part.GetComponent<Renderer>().sharedMaterial=wood;
                    Object.DestroyImmediate(part.GetComponent<Collider>());
                }
                Part("Oar shaft",new Vector3(side*.66f,0,0),new Vector3(2.3f,.045f,.045f));
                Part("Oar blade",new Vector3(side*1.85f,0,0),new Vector3(.64f,.06f,.20f));
                return pivot;
            }
            arrival.leftOar=Oar("Port rowing oar",-1);arrival.rightOar=Oar("Starboard rowing oar",1);
            var fill=new GameObject("Arrival reflected moonlight").AddComponent<Light>();fill.transform.SetParent(boat,false);fill.transform.localPosition=new Vector3(0,2,-1);fill.type=LightType.Point;fill.color=new Color(.65f,.78f,1);fill.intensity=1.1f;fill.range=6;
            ConfigureAdventureCombat(actor, controller, adventure, boat);
            EditorSceneManager.SaveScene(scene,AdventureScenePath);
            var scenes=EditorBuildSettings.scenes.ToList();
            if(!scenes.Any(s=>s.path==AdventureScenePath))scenes.Add(new EditorBuildSettingsScene(AdventureScenePath,true));
            else scenes.First(s=>s.path==AdventureScenePath).enabled=true;
            EditorBuildSettings.scenes=scenes.ToArray();AssetDatabase.SaveAssets();
            Debug.Log("BEACH_ADVENTURE_PREPARED: existing world locomotion, original animator, arrival sequence");
        }

        static void ConfigureAdventureCombat(GameObject actor, YuanQi3D.World.WorldPrototypeController controller,
            YuanQi3D.World.BeachAdventure adventure, Transform boat)
        {
            var muzzle=AssetDatabase.LoadAssetAtPath<Material>("Assets/Materials/SingleGun muzzle.mat");
            var projectile=AssetDatabase.LoadAssetAtPath<Material>("Assets/Materials/SingleGun projectile.mat");
            var audio=AssetDatabase.LoadAssetAtPath<YuanQi3D.Battle.BattleAudioLibrary>("Assets/Resources/BattleAudio.asset");
            var weapon=AssetDatabase.LoadAssetAtPath<GameObject>("Assets/Art/Weapons/SingleGunWeapon.prefab");
            if(!muzzle||!projectile||!audio||!weapon)throw new InvalidOperationException("Adventure combat assets are missing.");
            var presentation=actor.AddComponent<YuanQi3D.Battle.CombatantPresentation>();
            presentation.ConfigureEffects(muzzle);presentation.ConfigureWeapon(weapon);
            var guards=new List<YuanQi3D.Adventure.AdventureGuard>();
            foreach(var patrol in Object.FindObjectsByType<PortGuardPatrol>(FindObjectsSortMode.None).OrderBy(p=>p.name,StringComparer.Ordinal))
            {
                var guard=patrol.gameObject;
                foreach(var part in guard.GetComponentsInChildren<Transform>(true))GameObjectUtility.SetStaticEditorFlags(part.gameObject,0);
                var collider=guard.AddComponent<CapsuleCollider>();collider.center=new Vector3(0,.9f,0);collider.height=1.8f;collider.radius=.32f;
                var visual=guard.AddComponent<YuanQi3D.Battle.CombatantPresentation>();visual.ConfigureEffects(muzzle);
                var runtime=guard.AddComponent<YuanQi3D.Adventure.AdventureGuard>();
                runtime.ConfigureProgressId("harbor-guard-"+guards.Count);
                guards.Add(runtime);
            }
            var combat=actor.AddComponent<YuanQi3D.Flow.AdventureCombatController>();
            combat.world=controller;combat.beach=adventure;combat.boat=boat;combat.actor=presentation;
            combat.guards=guards.ToArray();combat.audioLibrary=audio;combat.projectileMaterial=projectile;
        }

        [MenuItem("YuanQi3D/Stowaway Beach/Generate Level")]
        public static void Generate()
        {
            Materials.Clear(); Models.Clear(); serial=0;
            // Invoke earth-builder's actual heightmap/TerrainData generation chain.
            WorldBuilderGenerator.GenerateFromFile(Root+"/Inputs/StowawayBeach.json");
            ground=Object.FindFirstObjectByType<Terrain>(); world=ground.transform.parent;
            foreach(string name in new[]{"Sea","Road","River","Sun"})
            { var node=world.Find(name); if(node) Object.DestroyImmediate(node.gameObject); }
            Ground(); ImportKit(); Ocean(); Coast(); GroundDetails(); Harbor(); Atmosphere(); Player();
            AssetDatabase.SaveAssets();
            EditorSceneManager.SaveScene(ground.gameObject.scene,ScenePath);
            // The intermediate earth-builder world contains only its base terrain. The finished scene is the entry.
            AssetDatabase.DeleteAsset(Output+"/World.unity");
            Debug.Log("STOWAWAY_BEACH_GENERATE_PASS");
        }

        static Material Mat(string name,Color color,float metal=0,float smooth=.25f,bool glow=false)
        {
            if(Materials.TryGetValue(name,out var existing)) return existing;
            var m=new Material(Shader.Find("Universal Render Pipeline/Lit")){name=name,enableInstancing=true};
            m.SetColor("_BaseColor",color); m.SetFloat("_Metallic",metal);m.SetFloat("_Smoothness",smooth);
            if(glow){m.EnableKeyword("_EMISSION");m.SetColor("_EmissionColor",color*2.3f);}
            else
            {
                var tex=new Texture2D(128,128,TextureFormat.RGB24,true){name=name+" grain",wrapMode=TextureWrapMode.Repeat};
                var pixels=new Color[128*128]; bool wood=name.Contains("Oak")||name.Contains("Wood");
                for(int y=0;y<128;y++)for(int x=0;x<128;x++)
                {
                    float v=.73f+.21f*Mathf.PerlinNoise(x*(wood?.18f:.10f),y*(wood?.018f:.10f))+.06f*Mathf.PerlinNoise(x*.8f,y*.8f);
                    pixels[y*128+x]=new Color(v,v,v);
                }
                tex.SetPixels(pixels);tex.Apply();AssetDatabase.CreateAsset(tex,Output+"/"+name+"-grain.asset");m.SetTexture("_BaseMap",tex);
            }
            AssetDatabase.CreateAsset(m,Output+"/"+name+".mat");Materials[name]=m;return m;
        }

        static float Height(float x,float z)=>ground.SampleHeight(new Vector3(x,0,z));
        static float Shore(float x)=>-26+.0035f*(x+12)*(x+12)+2.2f*Mathf.Sin(x*.065f);
        static float RouteDistance(Vector2 p)
        {
            float distance=float.MaxValue;
            for(int i=1;i<Route.Length;i++) {var v=Route[i]-Route[i-1];float t=Mathf.Clamp01(Vector2.Dot(p-Route[i-1],v)/v.sqrMagnitude);distance=Mathf.Min(distance,Vector2.Distance(p,Route[i-1]+v*t));}
            return distance;
        }

        static void Ground()
        {
            var data=ground.terrainData;
            // Remove 8-bit PNG terraces after earth-builder decodes its supported heightmap format.
            var heights=data.GetHeights(0,0,data.heightmapResolution,data.heightmapResolution);
            for(int pass=0;pass<3;pass++)
            {
                var smooth=(float[,])heights.Clone();int n=data.heightmapResolution;
                for(int z=1;z<n-1;z++)for(int x=1;x<n-1;x++)
                    smooth[z,x]=(heights[z,x]*4+heights[z-1,x]+heights[z+1,x]+heights[z,x-1]+heights[z,x+1])/8;
                heights=smooth;
            }
            data.SetHeights(0,0,heights);
            Color[] colors={new(.30f,.32f,.29f),new(.40f,.38f,.30f),new(.16f,.21f,.20f),new(.20f,.25f,.20f)};
            string[] names={"Wet shingle","Dry sand","Basalt grit","Coastal grass"};
            var layers=new TerrainLayer[4];
            for(int i=0;i<4;i++)
            {
                var tex=new Texture2D(256,256,TextureFormat.RGB24,true){name=names[i],wrapMode=TextureWrapMode.Repeat};
                var pix=new Color[256*256];var rng=new System.Random(921+i);
                for(int y=0;y<256;y++)for(int x=0;x<256;x++)
                {
                    float v=.74f+.23f*Mathf.PerlinNoise(x*.07f,y*.07f)+(float)rng.NextDouble()*.12f;
                    if(i==0 && Mathf.PerlinNoise(x*.32f,y*.32f)>.66f)v*=1.28f;
                    pix[y*256+x]=colors[i]*v;
                }
                tex.SetPixels(pix);tex.Apply();AssetDatabase.CreateAsset(tex,Output+"/Ground"+i+".asset");
                layers[i]=new TerrainLayer{diffuseTexture=tex,tileSize=new Vector2(i==0?3:5,i==0?3:5),smoothness=i==0?.55f:.12f};
                AssetDatabase.CreateAsset(layers[i],Output+"/Ground"+i+".terrainlayer");
            }
            data.terrainLayers=layers; data.alphamapResolution=512;
            var alpha=new float[512,512,4];
            for(int z=0;z<512;z++)for(int x=0;x<512;x++)
            {
                float wx=x/511f*256-128,wz=z/511f*256-128,h=Height(wx,wz),d=wz-Shore(wx);
                float path=1-Mathf.SmoothStep(0,1,Mathf.InverseLerp(1.1f,2.8f,RouteDistance(new Vector2(wx,wz))));
                float wet=1-Mathf.SmoothStep(0,1,Mathf.InverseLerp(3,12,d));
                float grass=Mathf.SmoothStep(0,1,Mathf.InverseLerp(14,32,d))*(1-path);
                float rock=Mathf.SmoothStep(0,1,Mathf.InverseLerp(12,22,h));
                alpha[z,x,0]=wet*(1-rock);alpha[z,x,1]=(1-wet)*(1-grass)*(1-rock);alpha[z,x,2]=rock;alpha[z,x,3]=grass*(1-wet)*(1-rock);
            }
            data.SetAlphamaps(0,0,alpha);EditorUtility.SetDirty(data);
            var m=new Material(Shader.Find("Universal Render Pipeline/Terrain/Lit"));AssetDatabase.CreateAsset(m,Output+"/BeachTerrain.mat");ground.materialTemplate=m;
            ground.drawInstanced=true;ground.heightmapPixelError=2;ground.basemapDistance=250;
        }

        static void ImportKit()
        {
            foreach(string name in new[]{"LandingBoat","BasaltA","BasaltB","CargoCrane","CargoCrate","OakBarrel"})
            {
                string path=Root+"/Models/"+name+".fbx";
                var importer=(ModelImporter)AssetImporter.GetAtPath(path);
                if(importer==null)throw new FileNotFoundException(path);
                importer.importAnimation=false;importer.importCameras=false;importer.importLights=false;importer.SaveAndReimport();
                var source=AssetDatabase.LoadAssetAtPath<GameObject>(path);
                // FBX root carries Blender's unit/axis conversion. Placement must not overwrite it.
                var obj=new GameObject(name);
                var imported=(GameObject)PrefabUtility.InstantiatePrefab(source);imported.transform.SetParent(obj.transform,false);
                foreach(var r in obj.GetComponentsInChildren<MeshRenderer>())
                    r.sharedMaterials=r.sharedMaterials.Select(m=>Mat(m.name.Replace(" (Instance)",""),m.color,m.name.Contains("Iron")?.6f:0,m.name=="Basalt"?.46f:.25f)).ToArray();
                foreach(var mf in obj.GetComponentsInChildren<MeshFilter>())
                    mf.gameObject.AddComponent<MeshCollider>().sharedMesh=mf.sharedMesh;
                Models[name]=PrefabUtility.SaveAsPrefabAsset(obj,Output+"/"+name+".prefab");Object.DestroyImmediate(obj);
            }
        }

        static GameObject Place(string model,Vector3 pos,Vector3 scale,float yaw=0)
        {
            var go=(GameObject)PrefabUtility.InstantiatePrefab(Models[model]);go.name=model+"_"+(serial++);go.transform.SetParent(world);
            go.transform.position=pos;go.transform.localScale=scale;go.transform.rotation=Quaternion.Euler(0,yaw,0);go.isStatic=true;return go;
        }

        static GameObject Box(string name,Vector3 pos,Vector3 size,Material mat,bool collider=true)
        {
            var go=GameObject.CreatePrimitive(PrimitiveType.Cube);go.name=name;go.transform.SetParent(world);go.transform.position=pos;go.transform.localScale=size;go.GetComponent<Renderer>().sharedMaterial=mat;
            if(!collider)Object.DestroyImmediate(go.GetComponent<Collider>());go.isStatic=true;return go;
        }

        static GameObject Rod(string name,Vector3 a,Vector3 b,float radius,Material mat,bool collider=true)
        {
            var go=GameObject.CreatePrimitive(PrimitiveType.Cylinder);go.name=name;go.transform.SetParent(world);go.transform.position=(a+b)*.5f;go.transform.up=(b-a).normalized;go.transform.localScale=new Vector3(radius*2,(b-a).magnitude*.5f,radius*2);go.GetComponent<Renderer>().sharedMaterial=mat;
            if(!collider)Object.DestroyImmediate(go.GetComponent<Collider>());go.isStatic=true;return go;
        }

        static void Ocean()
        {
            const int n=257;var v=new Vector3[n*n];var uv=new Vector2[v.Length];var t=new int[(n-1)*(n-1)*6];
            for(int z=0;z<n;z++)for(int x=0;x<n;x++){v[z*n+x]=new Vector3(x*2-256,5.98f,z*2-300);uv[z*n+x]=new Vector2(x,z);}
            int k=0;for(int z=0;z<n-1;z++)for(int x=0;x<n-1;x++){int a=z*n+x;t[k++]=a;t[k++]=a+n;t[k++]=a+1;t[k++]=a+1;t[k++]=a+n;t[k++]=a+n+1;}
            var mesh=new Mesh{name="Open sea",indexFormat=IndexFormat.UInt32,vertices=v,uv=uv,triangles=t};mesh.RecalculateNormals();mesh.RecalculateBounds();AssetDatabase.CreateAsset(mesh,Output+"/SeaMesh.asset");
            var water=new GameObject("Tidal sea",typeof(MeshFilter),typeof(MeshRenderer));water.transform.SetParent(world);water.GetComponent<MeshFilter>().sharedMesh=mesh;
            var mat=new Material(Shader.Find("YuanQi/Beach/CoastalWater"));AssetDatabase.CreateAsset(mat,Output+"/Sea.mat");water.GetComponent<Renderer>().sharedMaterial=mat;
        }

        static void Coast()
        {
            var rng=new System.Random(92701);
            for(int i=0;i<185;i++)
            {
                float x=-113+(float)rng.NextDouble()*226,z=Shore(x)-8+(float)rng.NextDouble()*34;
                float size=.13f+(float)Math.Pow(rng.NextDouble(),3)*1.9f;
                if(RouteDistance(new Vector2(x,z))<size*1.8f+3.1f || Vector2.Distance(new Vector2(x,z),new Vector2(-49,-14))<15 || (x>40&&z>26))continue;
                Place(i%2==0?"BasaltA":"BasaltB",new Vector3(x,Height(x,z)-.25f,z),new Vector3(size,size*(.5f+(float)rng.NextDouble()*.5f),size), (float)rng.NextDouble()*360);
            }
            // Broken escarpment; selected silhouette masses, not a regular rock wall.
            for(int i=0;i<13;i++)
            {
                float x=-120+i*20,z=91+12*Mathf.Sin(i*1.7f),s=5+(float)rng.NextDouble()*6;
                Place(i%2==0?"BasaltA":"BasaltB",new Vector3(x,Height(x,z)-4,z),new Vector3(s,s*(.65f+(float)rng.NextDouble()),s*.9f),(float)rng.NextDouble()*360);
            }
            foreach(var p in new[]{new Vector3(-67,0,-24),new Vector3(-69,0,-7),new Vector3(-34,0,-31),new Vector3(7,0,-30),new Vector3(34,0,-13)})
                Place("BasaltB",new Vector3(p.x,Height(p.x,p.z)-.45f,p.z),new Vector3(2.1f,1.5f,2.3f),p.x*7);
            var boat=Place("LandingBoat",new Vector3(-49,6.04f,-14),Vector3.one,68);boat.name="LandingBoat";
            var ropeMat=Mat("Mooring rope",new Color(.37f,.32f,.23f));
            Rod("Mooring line",new Vector3(-47,6.9f,-12),new Vector3(-45,7.0f,-8),.024f,ropeMat,false);
            Rod("Mooring stake",new Vector3(-45,6.2f,-8),new Vector3(-45,7.2f,-8),.09f,Materials["WeatheredOak"]);
            Place("OakBarrel",new Vector3(-54,Height(-54,-7),-7),Vector3.one*.75f,10);
            Place("CargoCrate",new Vector3(-55,Height(-55,-6),-6),Vector3.one*.8f,23);
            Lamp(new Vector3(-48,6.95f,-13),.55f,true);
            // Existing ZeroStyle production assets, placed away from the walking corridor.
            string[] trees={"Pine","Broadleaf","Sapling"};
            for(int i=0;i<110;i++)
            {
                float x=-112+(float)rng.NextDouble()*224,z=35+(float)rng.NextDouble()*78;
                if(RouteDistance(new Vector2(x,z))<7 ||(x>40&&x<105&&z<66))continue;
                var prefab=AssetDatabase.LoadAssetAtPath<GameObject>("Assets/Art/Environment/ZeroStyle/Prefabs/"+trees[i%3]+".prefab");
                if(prefab==null)throw new FileNotFoundException("ZeroStyle trees missing");
                var o=(GameObject)PrefabUtility.InstantiatePrefab(prefab);o.transform.SetParent(world);o.name="Coastal tree "+i;o.transform.position=new Vector3(x,Height(x,z)-.1f,z);o.transform.rotation=Quaternion.Euler(0,(float)rng.NextDouble()*360,0);o.transform.localScale=Vector3.one*(.65f+(float)rng.NextDouble()*.7f);
            }
            // Sparse stranded timbers and stepping stones mark the path without invented story signage.
            for(int i=0;i<12;i++)
            {float x=-40+i*7,z=Shore(x)+5;var o=Box("Driftwood",new Vector3(x,Height(x,z)+.1f,z),new Vector3(2.1f,.18f,.22f),Materials["WeatheredOak"]);o.transform.rotation=Quaternion.Euler(0,i*29,5);}
        }

        static void Lamp(Vector3 p,float scale=1,bool light=false)
        {
            var iron=Materials["HarborIron"];var glow=Mat("Lantern amber",new Color(1,.52f,.18f),0,.3f,true);
            Box("Lantern frame",p,new Vector3(.42f,.12f,.42f)*scale,iron,false);
            Box("Lantern glass",p+Vector3.up*.28f*scale,new Vector3(.25f,.46f,.25f)*scale,glow,false);
            Box("Lantern cap",p+Vector3.up*.55f*scale,new Vector3(.43f,.1f,.43f)*scale,iron,false);
            if(light){var l=new GameObject("Warm pool of light").AddComponent<Light>();l.transform.SetParent(world);l.transform.position=p+Vector3.up*.4f;l.type=LightType.Point;l.color=new Color(1,.61f,.29f);l.intensity=2.2f;l.range=8*scale;l.shadows=LightShadows.None;}
        }

        static void GroundDetails()
        {
            var verts=new List<Vector3>();var tris=new List<int>();var rng=new System.Random(277);
            // A shared bent-blade tuft mesh; geometry casts small silhouettes rather than opaque cards.
            for(int i=0;i<13;i++)
            {
                float angle=(float)rng.NextDouble()*Mathf.PI*2,h=.22f+(float)rng.NextDouble()*.42f;
                var side=new Vector3(Mathf.Cos(angle),0,Mathf.Sin(angle))*.025f;
                var origin=new Vector3((float)rng.NextDouble()*.30f-.15f,0,(float)rng.NextDouble()*.30f-.15f);
                var lean=new Vector3(Mathf.Sin(angle),0,Mathf.Cos(angle))*.20f;
                int a=verts.Count;verts.Add(origin-side);verts.Add(origin+side);verts.Add(origin+Vector3.up*h*.55f+lean*.3f-side*.65f);verts.Add(origin+Vector3.up*h*.55f+lean*.3f+side*.65f);verts.Add(origin+Vector3.up*h+lean);
                tris.AddRange(new[]{a,a+2,a+1,a+1,a+2,a+3,a+2,a+4,a+3});
            }
            var mesh=new Mesh{name="Salt grass tuft",vertices=verts.ToArray(),triangles=tris.ToArray()};mesh.RecalculateNormals();AssetDatabase.CreateAsset(mesh,Output+"/SaltGrass.asset");
            var mat=Mat("Salt grass",new Color(.30f,.32f,.22f));mat.SetFloat("_Cull",0);EditorUtility.SetDirty(mat);
            for(int i=0;i<420;i++)
            {
                float x=-105+(float)rng.NextDouble()*150,z=Shore(x)+15+(float)rng.NextDouble()*23;
                if(RouteDistance(new Vector2(x,z))<2.2f)continue;
                var go=new GameObject("Salt grass",typeof(MeshFilter),typeof(MeshRenderer));go.transform.SetParent(world);go.transform.position=new Vector3(x,Height(x,z),z);go.transform.rotation=Quaternion.Euler(0,(float)rng.NextDouble()*360,0);go.transform.localScale=Vector3.one*(.6f+(float)rng.NextDouble()*.8f);go.GetComponent<MeshFilter>().sharedMesh=mesh;go.GetComponent<Renderer>().sharedMaterial=mat;go.isStatic=true;
            }
            var pebble=new Mesh{name="Shingle pebble",vertices=new[]{new Vector3(0,.10f,0),new Vector3(-.15f,0,-.1f),new Vector3(.12f,0,-.14f),new Vector3(.18f,0,.06f),new Vector3(-.12f,0,.12f),new Vector3(0,-.035f,0)},triangles=new[]{0,2,1,0,3,2,0,4,3,0,1,4,5,1,2,5,2,3,5,3,4,5,4,1}};pebble.RecalculateNormals();AssetDatabase.CreateAsset(pebble,Output+"/Pebble.asset");
            var pebbles=new GameObject("Stranded shingle");pebbles.transform.SetParent(world);
            for(int i=0;i<1300;i++)
            {
                float x=-91+(float)rng.NextDouble()*150,z=Shore(x)+2+(float)rng.NextDouble()*14;
                var go=new GameObject("Pebble",typeof(MeshFilter),typeof(MeshRenderer));go.transform.SetParent(pebbles.transform);go.transform.position=new Vector3(x,Height(x,z)+.025f,z);go.transform.rotation=Quaternion.Euler(0,(float)rng.NextDouble()*360,0);go.transform.localScale=Vector3.one*(.4f+(float)rng.NextDouble()*1.1f);go.GetComponent<MeshFilter>().sharedMesh=pebble;go.GetComponent<Renderer>().sharedMaterial=Materials["Basalt"];go.isStatic=true;
            }
        }

        static void Harbor()
        {
            var stone=Mat("Harbor masonry",new Color(.30f,.34f,.34f));var iron=Materials["HarborIron"];var wood=Materials["WeatheredOak"];
            var glow=Mat("Energy conduit",new Color(.12f,.55f,.65f),.1f,.3f,true);
            // Cargo pier on piles: the long platform reads across the bay from the landing.
            Box("Cargo pier foundation",new Vector3(75,7.3f,22),new Vector3(46,2.2f,16),stone);
            for(int x=53;x<=97;x+=4)
            {
                for(int z=15;z<=29;z+=14)Rod("Pier pile",new Vector3(x,2,z),new Vector3(x,8.6f,z),.55f,stone);
                Box("Deck plank",new Vector3(x,8.47f,22),new Vector3(3.92f,.16f,15.8f),wood);
                Rod("Bollard",new Vector3(x,8.5f,15),new Vector3(x,9.1f,15),.16f,iron);
            }
            Place("CargoCrane",new Vector3(63,8.6f,22),Vector3.one,0);
            Place("CargoCrane",new Vector3(88,8.6f,25),Vector3.one*.83f,-16);
            // Freestanding retaining wall, with individually staggered blocks and coping.
            for(int row=0;row<4;row++)for(int i=0;i<19;i++)
            {float x=40+i*3+(row%2)*1.5f;if(x>57&&x<70)continue;Box("Sea wall ashlar",new Vector3(x,9.2f+row*.75f,43),new Vector3(2.94f,.70f,1.4f),stone);}
            for(int i=0;i<20;i++)
            {float x=40+i*3;if(x>57&&x<70)continue;Box("Coping",new Vector3(x,12.1f,43),new Vector3(2.95f,.3f,1.7f),stone);}
            // Two weathered cargo sheds with pitched roof plates, beams and lit clerestory.
            foreach(var p in new[]{new Vector3(78,10.6f,58),new Vector3(100,11.9f,73)})
            {
                Box("Warehouse walls",p+Vector3.up*4,new Vector3(15,8,12),stone);
                Box("Warehouse door",p+new Vector3(0,2.6f,-6.06f),new Vector3(4.3f,5.2f,.18f),wood);
                for(int i=-3;i<=3;i++)
                {
                    float x=p.x+i*2.25f;
                    Box("Facade timber",new Vector3(x,p.y+4,p.z-6.15f),new Vector3(.20f,8,.22f),iron);
                    if(Mathf.Abs(i)>1)Box("Warehouse window",new Vector3(x,p.y+5.6f,p.z-6.2f),new Vector3(1.1f,1.6f,.09f),Mat("Distant window",new Color(.77f,.39f,.15f),0,.3f,true),false);
                }
                for(int side=-1;side<=1;side+=2)
                {
                    var roof=Box("Pitched metal roof",p+new Vector3(side*3.9f,9.1f,0),new Vector3(8.6f,.20f,13.6f),iron);roof.transform.rotation=Quaternion.Euler(0,0,-side*20);
                    for(int j=-6;j<=6;j+=2){var seam=Box("Roof seam",p+new Vector3(side*3.9f,9.25f,j),new Vector3(8.65f,.10f,.07f),Materials["OxidizedIron"],false);seam.transform.rotation=roof.transform.rotation;}
                }
            }
            // Conduits on steel trestles disappearing into the island.
            for(int i=0;i<8;i++)
            {
                float x=86+i*3,z=42+i*7,y=15+i*.4f;
                Rod("Conduit support",new Vector3(x,Height(x,z),z),new Vector3(x,y,z),.19f,iron);
                Rod("Main transport pipe",new Vector3(x,y,z),new Vector3(x+3,y+.4f,z+7),.65f,iron);
                Rod("Energy pipe",new Vector3(x-1.6f,y,z),new Vector3(x+1.4f,y+.4f,z+7),.19f,glow,false);
            }
            var rng=new System.Random(9272);
            for(int i=0;i<22;i++)
            {float x=54+(float)rng.NextDouble()*42,z=20+(float)rng.NextDouble()*9;if(Mathf.Abs(x-63)<4||Mathf.Abs(x-88)<4)continue;Place("CargoCrate",new Vector3(x,8.58f,z),Vector3.one*(.8f+(float)rng.NextDouble()*.5f),(float)rng.NextDouble()*20);}
            for(int i=0;i<9;i++)
            {float x=51+i*5.7f;Rod("Pier lamp post",new Vector3(x,8.5f,16),new Vector3(x,11.9f,16),.075f,iron);Lamp(new Vector3(x,11.9f,16),1,i%3==0);}
            // Arrival gate: path remains open between solid posts; no unimplemented battle trigger.
            for(int side=-1;side<=1;side+=2)
            {var p=new Vector3(64+side*4,Height(64+side*4,48),48);Box("Outpost gate pier",p+Vector3.up*2.5f,new Vector3(1.1f,5,1.2f),stone);Lamp(p+Vector3.up*5,1,true);}
            var hut=AssetDatabase.LoadAssetAtPath<GameObject>("Assets/Art/Environment/ZeroStyle/Prefabs/Cottage.prefab");
            var instance=(GameObject)PrefabUtility.InstantiatePrefab(hut);instance.name="Outpost lodge";instance.transform.SetParent(world);instance.transform.position=new Vector3(53,Height(53,51),51);instance.transform.rotation=Quaternion.Euler(0,35,0);

            // One environmental port guard loops around the cargo pier. The
            // component owns presentation movement only; it is not a battle trigger.
            var guardPrefab=AssetDatabase.LoadAssetAtPath<GameObject>("Assets/Art/Characters/PortGuard/PortGuard.prefab");
            if(guardPrefab==null)throw new FileNotFoundException("Build the PortGuard prefab before generating the beach.");
            var guard=(GameObject)PrefabUtility.InstantiatePrefab(guardPrefab);guard.name="Port Guard Harbor Patrol";guard.transform.SetParent(world);
            foreach(var part in guard.GetComponentsInChildren<Transform>(true))GameObjectUtility.SetStaticEditorFlags(part.gameObject,0);
            var capsule=guard.AddComponent<CapsuleCollider>();capsule.height=1.8f;capsule.radius=.28f;capsule.center=Vector3.up*.9f;
            guard.AddComponent<PortGuardPatrol>().Configure(new[]{
                new Vector3(54,8.58f,17.4f),new Vector3(76,8.58f,17.4f),new Vector3(96,8.58f,17.4f),
                new Vector3(96,8.58f,29.2f),new Vector3(76,8.58f,29.2f),new Vector3(54,8.58f,29.2f)
            });
        }

        static void Atmosphere()
        {
            var sun=new GameObject("Moonlight").AddComponent<Light>();sun.transform.SetParent(world);sun.type=LightType.Directional;sun.color=new Color(.59f,.75f,.91f);sun.intensity=1.05f;sun.shadows=LightShadows.Soft;sun.transform.rotation=Quaternion.Euler(38,-145,0);
            RenderSettings.ambientMode=AmbientMode.Trilight;RenderSettings.ambientSkyColor=new Color(.34f,.44f,.53f);RenderSettings.ambientEquatorColor=new Color(.24f,.32f,.37f);RenderSettings.ambientGroundColor=new Color(.15f,.20f,.23f);
            RenderSettings.fog=true;RenderSettings.fogMode=FogMode.ExponentialSquared;RenderSettings.fogDensity=.0052f;RenderSettings.fogColor=new Color(.14f,.215f,.25f);
            var sky=new Material(Shader.Find("YuanQi/Beach/MoonSky"));AssetDatabase.CreateAsset(sky,Output+"/MoonSky.mat");RenderSettings.skybox=sky;
            var profile=ScriptableObject.CreateInstance<VolumeProfile>();
            AssetDatabase.CreateAsset(profile,Output+"/CoastalGrade.asset");
            var bloom=profile.Add<Bloom>(true);bloom.intensity.Override(.22f);bloom.threshold.Override(.8f);bloom.scatter.Override(.55f);
            var tone=profile.Add<Tonemapping>(true);tone.mode.Override(TonemappingMode.Neutral);
            var grade=profile.Add<ColorAdjustments>(true);grade.postExposure.Override(.2f);grade.contrast.Override(7);grade.saturation.Override(-8);
            var vignette=profile.Add<Vignette>(true);vignette.intensity.Override(.13f);vignette.smoothness.Override(.45f);
            foreach(var component in profile.components)AssetDatabase.AddObjectToAsset(component,profile);
            var volume=new GameObject("Coastal color grade").AddComponent<Volume>();volume.transform.SetParent(world);volume.isGlobal=true;volume.sharedProfile=profile;
            EditorUtility.SetDirty(profile);
            var mistTexture=new Texture2D(128,128,TextureFormat.RGBA32,true){name="Soft coastal mist",wrapMode=TextureWrapMode.Clamp};var colors=new Color[128*128];
            for(int y=0;y<128;y++)for(int x=0;x<128;x++)
            {float dx=(x-63.5f)/63.5f,dy=(y-63.5f)/63.5f;float a=Mathf.Pow(Mathf.Clamp01(1-dx*dx-dy*dy),2)*(.55f+.45f*Mathf.PerlinNoise(x*.065f,y*.09f));colors[y*128+x]=new Color(1,1,1,a);}
            mistTexture.SetPixels(colors);mistTexture.Apply();AssetDatabase.CreateAsset(mistTexture,Output+"/MistTexture.asset");
            var mistMat=new Material(Shader.Find("Universal Render Pipeline/Particles/Unlit"));mistMat.SetTexture("_BaseMap",mistTexture);mistMat.SetColor("_BaseColor",Color.white);mistMat.SetFloat("_Surface",1);mistMat.SetFloat("_Blend",0);mistMat.SetFloat("_SrcBlend",(float)BlendMode.SrcAlpha);mistMat.SetFloat("_DstBlend",(float)BlendMode.OneMinusSrcAlpha);mistMat.SetFloat("_ZWrite",0);mistMat.SetFloat("_Cull",0);mistMat.EnableKeyword("_SURFACE_TYPE_TRANSPARENT");mistMat.renderQueue=3000;AssetDatabase.CreateAsset(mistMat,Output+"/SeaMist.mat");
            var mist=new GameObject("Low sea mist").AddComponent<ParticleSystem>();mist.transform.SetParent(world);mist.transform.position=new Vector3(12,7.9f,-4);mist.Stop(true,ParticleSystemStopBehavior.StopEmittingAndClear);mist.useAutoRandomSeed=false;mist.randomSeed=927;
            var main=mist.main;main.duration=90;main.loop=true;main.prewarm=true;main.startLifetime=90;main.startSpeed=.10f;main.startSize3D=true;main.startSizeX=new ParticleSystem.MinMaxCurve(20,38);main.startSizeY=new ParticleSystem.MinMaxCurve(2.2f,4);main.startSizeZ=1;main.startColor=new Color(.43f,.55f,.60f,.11f);main.maxParticles=80;
            var emission=mist.emission;emission.rateOverTime=.7f;var shape=mist.shape;shape.shapeType=ParticleSystemShapeType.Box;shape.scale=new Vector3(180,1,32);
            var psRenderer=mist.GetComponent<ParticleSystemRenderer>();psRenderer.sharedMaterial=mistMat;psRenderer.renderMode=ParticleSystemRenderMode.Billboard;mist.Play();
        }

        static void Player()
        {
            var player=new GameObject("Beach Explorer");player.transform.SetParent(world);player.transform.position=new Vector3(-48,Height(-48,-6)+.15f,-6);
            var cc=player.AddComponent<CharacterController>();cc.height=1.8f;cc.radius=.28f;cc.center=Vector3.up*.9f;cc.stepOffset=.32f;cc.slopeLimit=48;
            var hero=AssetDatabase.LoadAssetAtPath<GameObject>("Assets/Art/Characters/ZeroV04Visual.prefab");
            var visual=(GameObject)PrefabUtility.InstantiatePrefab(hero);visual.transform.SetParent(player.transform,false);
            foreach(var c in visual.GetComponentsInChildren<Collider>())Object.DestroyImmediate(c);
            var camera=new GameObject("Beach Camera",typeof(Camera),typeof(AudioListener)).GetComponent<Camera>();camera.tag="MainCamera";camera.transform.SetParent(world);camera.nearClipPlane=.08f;camera.farClipPlane=700;camera.fieldOfView=55;camera.clearFlags=CameraClearFlags.Skybox;camera.allowHDR=true;
            var cameraData=camera.gameObject.AddComponent<UniversalAdditionalCameraData>();cameraData.renderPostProcessing=true;cameraData.antialiasing=AntialiasingMode.SubpixelMorphologicalAntiAliasing;cameraData.antialiasingQuality=AntialiasingQuality.High;
            camera.transform.position=new Vector3(-52,10,-12);camera.transform.LookAt(new Vector3(35,17,30));
            var explorer=player.AddComponent<BeachExplorer>();explorer.view=camera;explorer.visual=visual.transform;explorer.terrain=ground;explorer.spawn=player.transform.position;explorer.route=Route.Select(p=>new Vector3(p.x,Height(p.x,p.y),p.y)).ToArray();
        }

        public static void Verify()
        {
            EditorSceneManager.OpenScene(ScenePath);
            ground=Object.FindFirstObjectByType<Terrain>();
            if(ground==null||ground.terrainData.heightmapResolution!=1025||ground.terrainData.terrainLayers.Length!=4)throw new Exception("Terrain data contract failed");
            foreach(var r in Object.FindObjectsByType<Renderer>(FindObjectsSortMode.None))
                foreach(var m in r.sharedMaterials)if(m==null||m.shader==null||!m.shader.isSupported||m.shader.name=="Standard")throw new Exception("Unsupported material on "+r.name);
            var explorer=Object.FindFirstObjectByType<BeachExplorer>();if(explorer==null||explorer.route.Length!=8)throw new Exception("Explorer or route missing");
            var patrol=Object.FindFirstObjectByType<PortGuardPatrol>();
            if(patrol==null||patrol.WaypointCount!=6)throw new Exception("Port guard harbor patrol missing");
            var guardRenderer=patrol.GetComponentInChildren<SkinnedMeshRenderer>(true);
            var guardAnimator=patrol.GetComponentInChildren<Animator>(true);
            if(guardRenderer==null||guardRenderer.rootBone==null||guardAnimator==null||guardAnimator.runtimeAnimatorController==null)
                throw new Exception("Port guard rig or reused animation controller missing");
            Physics.SyncTransforms();
            foreach(var p in explorer.route)
            {if(p.y<6.4f)throw new Exception("Route submerged "+p);if(!Physics.Raycast(p+Vector3.up*30,Vector3.down,out _,40))throw new Exception("Route collider missing");}
            foreach(string model in new[]{"LandingBoat","BasaltA","BasaltB","CargoCrane","CargoCrate","OakBarrel"})
            {
                var prefab=AssetDatabase.LoadAssetAtPath<GameObject>(Output+"/"+model+".prefab");if(prefab==null||prefab.GetComponentInChildren<MeshCollider>()==null)throw new Exception("Kit collider missing "+model);
                var instance=(GameObject)PrefabUtility.InstantiatePrefab(prefab);
                var renderers=instance.GetComponentsInChildren<Renderer>();var bounds=renderers[0].bounds;
                foreach(var r in renderers)bounds.Encapsulate(r.bounds);
                Debug.Log("BEACH_MODEL_METERS "+model+" "+bounds.size);
                bool valid=model=="CargoCrane"?bounds.size.y>21&&bounds.size.y<23:model=="LandingBoat"?bounds.size.z>5.6f&&bounds.size.z<6:bounds.size.y>.9f&&bounds.size.y<2.2f;
                Object.DestroyImmediate(instance);if(!valid)throw new Exception("Kit axis/scale failure "+model+" "+bounds.size);
            }
            Debug.Log("STOWAWAY_BEACH_VERIFY_PASS terrain, materials, 8 route anchors, 6 kit colliders, rigged harbor patrol");
        }
    }
}
