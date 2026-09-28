using System;
using System.Collections;
using System.IO;
using UnityEngine;
using UnityEngine.InputSystem;

namespace YuanQi.StowawayBeach
{
    // Standalone environmental level: owns movement/review only, no adventure save or battle state.
    public sealed class BeachExplorer : MonoBehaviour
    {
        public Camera view;
        public Transform visual;
        public Terrain terrain;
        public Vector3 spawn;
        public Vector3[] route;
        CharacterController body;
        float yaw = 45, pitch = 12, fall;
        bool flying, reviewing;
        int story;
        Font font;
        static readonly Vector3[] Shots = {
            new(-60,9.5f,-24), new(-56,9,-18), new(-30,12,8), new(23,14,14),
            new(64,12,37), new(72,10.2f,12.5f), new(-81,39,-61), new(105,38,64), new(-30,43,87) };
        static readonly Vector3[] Targets = {
            new(38,16,20), new(-49,6.8f,-14), new(63,20,25), new(74,18,35),
            new(64,11,52), new(76,9.4f,18), new(7,9,13), new(0,8,0), new(-15,7,-25) };
        static readonly string[] ShotNames = { "landing", "boat", "shore-path", "harbor", "outpost", "harbor-patrol", "overview", "reverse-coast", "north" };

        void Start()
        {
            Application.runInBackground = true;
            body = GetComponent<CharacterController>();
            font = Font.CreateDynamicFontFromOSFont(new[] { "Microsoft YaHei", "Arial" }, 18);
            var args = Environment.GetCommandLineArgs();
            int index = Array.IndexOf(args, "-beachReview");
            if (index >= 0 && index + 1 < args.Length)
            { reviewing = true; StartCoroutine(Review(Path.GetFullPath(args[index + 1]))); }
        }

        void Update()
        {
            if (reviewing || Keyboard.current == null || Mouse.current == null) return;
            var k = Keyboard.current; var m = Mouse.current;
            if (k.escapeKey.wasPressedThisFrame) Cursor.lockState = CursorLockMode.None;
            if (m.rightButton.wasPressedThisFrame) Cursor.lockState = CursorLockMode.Locked;
            if (m.rightButton.wasReleasedThisFrame) Cursor.lockState = CursorLockMode.None;
            if (m.rightButton.isPressed)
            { var d = m.delta.ReadValue(); yaw += d.x * .12f; pitch = Mathf.Clamp(pitch - d.y * .12f, -35, 70); }
            if (k.tabKey.wasPressedThisFrame) { flying = !flying; fall = 0; visual.gameObject.SetActive(!flying); }
            if (k.rKey.wasPressedThisFrame) ResetPosition();
            if (k.eKey.wasPressedThisFrame && !flying) story = (story + 1) % 3;
            transform.rotation = Quaternion.Euler(0, yaw, 0);
            var move = transform.right * ((k.dKey.isPressed ? 1 : 0) - (k.aKey.isPressed ? 1 : 0)) +
                       transform.forward * ((k.wKey.isPressed ? 1 : 0) - (k.sKey.isPressed ? 1 : 0));
            float speed = k.leftShiftKey.isPressed ? (flying ? 18 : 5) : (flying ? 9 : 2.6f);
            move = Vector3.ClampMagnitude(move, 1) * speed;
            var animator = visual.GetComponentInChildren<Animator>();
            if (animator != null) animator.SetFloat("MoveSpeed", move.magnitude);
            if (flying) move.y = ((k.eKey.isPressed ? 1 : 0) - (k.qKey.isPressed ? 1 : 0)) * speed;
            else { if (body.isGrounded && fall < 0) fall = -2; if (body.isGrounded && k.spaceKey.wasPressedThisFrame) fall = 5; fall += Physics.gravity.y * Time.deltaTime; move.y = fall; }
            body.Move(move * Time.deltaTime);
            if (!flying && (transform.position.y < 5.6f || Mathf.Abs(transform.position.x) > 120 || Mathf.Abs(transform.position.z) > 120)) ResetPosition();
            UpdateCamera();
        }

        void UpdateCamera()
        {
            Vector3 target = transform.position + Vector3.up * 1.5f;
            Quaternion rot = Quaternion.Euler(pitch, yaw, 0);
            Vector3 desired = flying ? target : target - rot * Vector3.forward * 5;
            if (!flying && Physics.SphereCast(target, .2f, (desired-target).normalized, out var hit, 5, ~0, QueryTriggerInteraction.Ignore))
                desired = target + (desired-target).normalized * Mathf.Max(.5f, hit.distance - .15f);
            view.transform.position = desired; view.transform.rotation = rot;
        }

        void ResetPosition() { body.enabled = false; transform.position = spawn; body.enabled = true; fall = 0; }

        void OnGUI()
        {
            if (reviewing) return;
            var text = new GUIStyle(GUI.skin.label) { font = font, fontSize = 17, wordWrap = true };
            text.normal.textColor = new Color(.83f,.88f,.88f);
            GUI.color = new Color(.035f,.06f,.075f,.86f); GUI.DrawTexture(new Rect(24,24,330,76),Texture2D.whiteTexture); GUI.color=Color.white;
            GUI.Label(new Rect(40,32,310,30), "01  /  偷渡海滩", new GUIStyle(text) { fontSize = 24 });
            GUI.Label(new Rect(40,66,305,30), "元初岛 · 月夜登陆", text);
            GUI.Label(new Rect(26,Screen.height-65,Screen.width-52,60), flying ? "飞行查看  ·  WASD 移动 / Q E 升降 / 右键转向 / Tab 返回步行 / R 回登陆点" : "WASD 移动  ·  右键转向  ·  Shift 跑步  ·  空格跳跃  ·  E 阅读  ·  Tab 飞行查看  ·  R 回登陆点", text);
            if (story > 0)
            {
                string line = story == 1 ? "海雾贴着漆黑的礁石缓慢移动，潮水一次次淹没小艇留下的痕迹。" : "远处本该沉睡的岛屿却灯火通明，巨大的吊机与输送管在夜色中持续运转，低沉的机械声甚至压过了潮声。";
                GUI.color=new Color(.025f,.045f,.06f,.9f); GUI.DrawTexture(new Rect(Screen.width*.2f,Screen.height-170,Screen.width*.6f,92),Texture2D.whiteTexture); GUI.color=Color.white;
                GUI.Label(new Rect(Screen.width*.2f+20,Screen.height-158,Screen.width*.6f-40,80),line,text);
            }
            if (Vector3.Distance(transform.position,route[^1]) < 9)
                GUI.Label(new Rect(Screen.width/2-180,110,360,50),"前方：港口哨所\n本次海滩场景的路线终点",text);
        }

        IEnumerator Review(string folder)
        {
            Directory.CreateDirectory(folder);
            var patrol=FindFirstObjectByType<PortGuardPatrol>();
            if(patrol==null)
            {File.WriteAllText(Path.Combine(folder,"result.txt"),"FAIL: harbor patrol missing");Application.Quit(2);yield break;}
            float patrolStart=patrol.DistanceTravelled;
            yield return new WaitForSeconds(1);
            if(patrol.DistanceTravelled<patrolStart+.35f)
            {File.WriteAllText(Path.Combine(folder,"result.txt"),"FAIL: harbor guard did not patrol");Application.Quit(2);yield break;}
            // Move the actual CharacterController along the intended corridor, not a teleport-only height check.
            body.enabled = false; transform.position = route[0]+Vector3.up*.15f; body.enabled = true;
            for (int i=1;i<route.Length;i++)
            {
                float deadline=Time.realtimeSinceStartup+35;
                while (Vector2.Distance(new Vector2(transform.position.x,transform.position.z),new Vector2(route[i].x,route[i].z)) > .6f)
                {
                    var delta=route[i]-transform.position; delta.y=0;
                    body.Move((delta.normalized*6+Vector3.down*5)*Time.deltaTime);
                    if (Time.realtimeSinceStartup>deadline || transform.position.y<5.7f)
                    { File.WriteAllText(Path.Combine(folder,"result.txt"),"FAIL route segment "+i+" position "+transform.position); Application.Quit(2); yield break; }
                    yield return null;
                }
            }
            body.enabled=false; visual.gameObject.SetActive(false);
            for(int i=0;i<Shots.Length;i++)
            {
                view.transform.position=Shots[i]; view.transform.LookAt(Targets[i]);
                yield return new WaitForSeconds(.65f); yield return new WaitForEndOfFrame();
                ScreenCapture.CaptureScreenshot(Path.Combine(folder,ShotNames[i]+".png"));
                yield return new WaitForSeconds(.25f);
            }
            transform.position=spawn;body.enabled=true;visual.gameObject.SetActive(true);yaw=45;pitch=12;story=1;reviewing=false;UpdateCamera();
            yield return new WaitForSeconds(.7f);yield return new WaitForEndOfFrame();
            ScreenCapture.CaptureScreenshot(Path.Combine(folder,"gameplay.png"));yield return new WaitForSeconds(.3f);
            File.WriteAllText(Path.Combine(folder,"result.txt"),"PASS: CharacterController traversed 7 route segments; rigged guard moved around harbor; 9 environmental views plus gameplay UI captured. Human controls/audio/performance acceptance not claimed.");
            Debug.Log("STOWAWAY_BEACH_PLAYER_PASS"); Application.Quit(0);
        }

        void OnDisable() { Cursor.lockState=CursorLockMode.None; if(font) Destroy(font); }
    }
}
