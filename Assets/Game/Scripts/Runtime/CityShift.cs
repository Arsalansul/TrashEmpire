using UnityEngine;
using UnityEngine.InputSystem;

namespace TrashEmpire
{
    public sealed class CityShift : MonoBehaviour
    {
        public Transform worker, helper;
        public GameObject line, park, barrier;
        public Transform[] plastic;
        public Vector3 sale, backpack, crusher, hire, gate;
        CharacterController motor;
        Camera view;
        Vector2 origin;
    
        Transform[] stack;
        CrewMotion playerMotion, helperMotion;
        Transform helperBottle;
        int remaining, cash, count, stage, cleaned;
        float nextPickup, nextSale;
        bool[] swept;
        int reserved = -1;
        bool carrying;
        int waypoint;
        readonly Vector3[] route={new(-10,0,-1),new(-10,0,-8.7f)};
        readonly int[] price = {25,100,200,500};

        void Start()
        {
            view = Camera.main;
            worker.rotation=Quaternion.Euler(0,145,0);
            view.orthographicSize = 7;
            motor = worker.GetComponent<CharacterController>();
            remaining=plastic.Length;

            swept = new bool[plastic.Length];

            playerMotion=worker.gameObject.AddComponent<CrewMotion>();
            helperMotion=helper.gameObject.AddComponent<CrewMotion>();
            helperBottle=Instantiate(plastic[0],helperMotion.Load);
            helperBottle.localPosition=Vector3.zero;
            helperBottle.localRotation=Quaternion.Euler(0,0,90);
            helperBottle.gameObject.SetActive(false);
            stack = new Transform[10];
            for(int i=0;i<10;i++){
                stack[i]=Instantiate(plastic[0],playerMotion.Load);
                stack[i].localPosition=new Vector3(0,i*.34f,0);
                stack[i].localRotation=Quaternion.Euler(0,0,90);
                stack[i].gameObject.SetActive(false);
            }
            line.SetActive(false);
            helper.gameObject.SetActive(false);
            park.SetActive(false);
            barrier.SetActive(true);
        }

        static float Distance(Vector3 a,Vector3 b) => Vector2.Distance(new(a.x,a.z),new(b.x,b.z));
        Vector3 Target => stage switch {0=>backpack,1=>crusher,2=>hire,_=>gate};
        int Capacity => stage==0?5:10;

        int Nearest(Vector3 p,float limit)
        {
            int best=-1;
            for(int i=0;i<plastic.Length;i++){
                if(i==reserved || !plastic[i].gameObject.activeSelf) continue;
                float d=Distance(plastic[i].position,p);
                if(d<limit){limit=d;best=i;}
            }
            return best;
        }

        void Take(int i)
        {
            plastic[i].gameObject.SetActive(false);
            if(!swept[i]){swept[i]=true;cleaned++;}
            if(--remaining==0){
                remaining=plastic.Length;
                // Fresh deliveries never affect the completed street.
                for(int j=0;j<plastic.Length;j++){
                    plastic[j].position=new Vector3(-3-(j/10)*5-(j%5)*.37f,.09f,5.9f+(j%10)/5*.4f);
                    plastic[j].gameObject.SetActive(true);
                }
            }
        }

        void Update()
        {
            var k=Keyboard.current;
            Vector2 move=Vector2.zero;
            if(k!=null) move=new Vector2((k.dKey.isPressed?1:0)-(k.aKey.isPressed?1:0),
                (k.wKey.isPressed?1:0)-(k.sKey.isPressed?1:0));
            var pointer=Pointer.current;
            if(pointer!=null && pointer.press.isPressed){
                if(pointer.press.wasPressedThisFrame) origin=pointer.position.ReadValue();
                move=(pointer.position.ReadValue()-origin)/75;
            }
            move=Vector2.ClampMagnitude(move,1);
            var delta=Quaternion.Euler(0,view.transform.eulerAngles.y,0)*new Vector3(move.x,0,move.y);
            if(delta.sqrMagnitude>.001f) worker.forward=delta;
            var p=worker.position;
            var dest=p+delta*(Time.deltaTime*6);
            dest.x=Mathf.Clamp(dest.x,-38,37);
            dest.z=Mathf.Clamp(dest.z,-24,14);
            dest.y=.09f;
            motor.Move(dest-p);
            p=worker.position;
            view.transform.position=p+Vector3.up-view.transform.forward*42;

            if(count<Capacity && Time.time>=nextPickup){
                int i=Nearest(p,1.65f);
                if(i>=0){
                    Take(i);
                    playerMotion.Pickup();
                    stack[count++].gameObject.SetActive(true);
                    nextPickup=Time.time+.11f;
                }
            }
            bool processed=stage>=2 && Distance(p,crusher)<2;
            if(count>0 && (processed || Distance(p,sale)<1.9f) && Time.time>=nextSale){
                stack[--count].gameObject.SetActive(false);
                cash+=processed?10:5;
                nextSale=Time.time+.08f;
            }
            if(stage<4 && cash>=price[stage] && Distance(p,Target)<1.6f && (stage!=3 || cleaned==plastic.Length)){
                cash-=price[stage++];
                line.SetActive(stage>=2);
                if(stage==3)waypoint=2;
                helper.gameObject.SetActive(stage>=3);
                park.SetActive(stage>=4);
                barrier.SetActive(stage<4);
            }
            playerMotion.Burden=count/(float)Capacity;
            if(stage>=3){
                Assist(Time.deltaTime);
                helperMotion.Burden=carrying?.5f:0f;
                if(helperBottle.gameObject.activeSelf!=carrying)helperBottle.gameObject.SetActive(carrying);
            }
        }

        void Assist(float dt)
        {
            if(!carrying && reserved<0) reserved=Nearest(helper.position,100);
            if(!carrying && reserved<0)return;
            var goal=waypoint<2?route[carrying?waypoint:1-waypoint]:carrying?sale:plastic[reserved].position;
            goal.y=helper.position.y;
            helper.position=Vector3.MoveTowards(helper.position,goal,4*dt);
            if(Distance(helper.position,goal)>.3f)helper.LookAt(goal);
            else if(waypoint<2)waypoint++;
            else if(carrying){cash+=5;carrying=false;waypoint=0;}
            else{helperMotion.Pickup();Take(reserved);reserved=-1;carrying=true;waypoint=0;}
        }

        void Panel(Rect area,string label)
        {
            GUI.color=new Color(.07f,.13f,.19f,.92f);
            GUI.DrawTexture(area,Texture2D.whiteTexture);
            GUI.color=Color.white;
            GUI.Label(area,label,new GUIStyle(GUI.skin.label){alignment=TextAnchor.MiddleCenter,fontStyle=FontStyle.Bold,normal={textColor=Color.white}});
        }

        void OnGUI()
        {
            float scale=Mathf.Max(.65f,Mathf.Min(Screen.width/850f,Screen.height/460f));
            GUI.matrix=Matrix4x4.Scale(new Vector3(scale,scale,1));
            string task=stage switch {0=>"Рюкзак $25",1=>"Дробилка $100",2=>"Уборщик $200",3=>"Парк $500",_=>"Парк открыт"};
            Panel(new Rect(12,12,365,31),$"${cash}    |    {count}/{Capacity}    |    Улица {cleaned*100/plastic.Length}%    |    {task}");
            int near=Nearest(worker.position,100);
            bool collect=stage<4 && (cash<price[stage] || stage==3 && cleaned<plastic.Length);
            bool sell=count==Capacity || near<0 || count>0 && (Distance(worker.position,sale)<1.9f || stage>=2 && Distance(worker.position,crusher)<2);
            Vector3 point=!collect?Target:sell?(stage>=2?crusher:sale):plastic[near].position;
            var screen=view.WorldToScreenPoint(point+Vector3.up);
            float x=Mathf.Clamp(screen.x/scale-62,5,Screen.width/scale-129);
            float y=Mathf.Clamp((Screen.height-screen.y)/scale,50,Screen.height/scale-35);
            if(stage<4)Panel(new Rect(x,y,124,28),!collect?task:sell?(stage>=2?"Переработка":"Приёмка"):"Пластик");
        }
    }
}
