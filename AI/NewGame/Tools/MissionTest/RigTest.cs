using System;
using System.Reflection;
using System.Linq;
using System.Text.Json;
using System.IO;
using UnityEngine;
using Rig=LastConvoy.ConvoyLayerPreview;
using D=LastConvoy.ConvoyLayerPreview.Direction;
using G=LastConvoy.ConvoyLayerPreview.Gun;
public static class RigTest
{
    static Rig rig = new GameObject("Test rig").AddComponent<Rig>();
    static float[][] reference=JsonSerializer.Deserialize<float[][]>(File.ReadAllText("Logs/Check/reference.json"));
    static Texture2D parts=Resources.Load<Texture2D>("ConvoyLayers/Parts");
    static float maxErr;
    static int cursor,total;
    static void Assert(bool ok,string msg){if(!ok)throw new Exception($"Pose {total}, reference {cursor}: {msg}");}
    static void Invoke(string name) => typeof(Rig).GetMethod(name,BindingFlags.Instance|BindingFlags.NonPublic).Invoke(rig,null);
    static void Validate(bool compare=true){
        total++;
        int visible=0;
        foreach(var v in GameObject.Views){
            if(!v.enabled)continue;
            Assert(v.sprite!=null,"empty sprite");
            var p=v.transform.localPosition;
            Assert(float.IsFinite(p.x+p.y+v.transform.localRotation.z+v.transform.localScale.x+v.transform.localScale.y),"nonfinite transform");
            if(v.sprite.texture==parts)visible++;
        }
        int expected = 20+(rig.jacket==Rig.Style.Ranger?2:0)+(rig.weapon==G.Sweeper?1:0)
                     -(rig.pack==Rig.Accessory.Hidden?1:0)-(rig.scarf==Rig.Accessory.Hidden?2:0);
        Assert(visible==expected,$"expected {expected} visible parts, saw {visible}");
        var m=rig.MuzzleLocal;
        Assert(float.IsFinite(m.x+m.y),"nonfinite tip");
        Assert(rig.muzzleMarker.localPosition==(Vector3)m,"marker not synchronized");
        var prev=rig.Sample;
        Invoke("LateUpdate");
        Assert(prev==rig.Sample&&m==rig.MuzzleLocal,"clock overwritten");
        if(compare){
            var check=reference[cursor++];
            float delta=(new Vector2(m.x*80,m.y*-80)-new Vector2(check[0],check[1])).magnitude*.4f;
            maxErr=MathF.Max(delta,maxErr);
            Assert(delta<.005,$"tip error {delta} logical px at {rig.weapon}/{rig.run}/{rig.aim}/{rig.Sample}");
        }
    }
    static void GunMatrix(){
        for(int g=0; g<5; g++)for(int d=0; d<8; d++){
            rig.Wear(0,0,0,0,0,g);
            for(int r=0;r<8;r++)for(int i=0;i<24;i++){
                rig.ResetPose();
                rig.Pose((D)r,(D)d,true,(i+.25f)*55f/32f/24f,.016f,(i%9)*.027f,-1,false);
                Assert(rig.Sample==i,"bad stride frame");
                Validate();
            }
            for(int i=0;i<96;i++){
                rig.ResetPose();
                rig.Pose(D.E,(D)d,false,0,(i+.25f)/25f,10,-1,false);
                Assert(rig.Sample==i,"bad idle frame");
                Validate();
            }
        }
        Console.WriteLine($"PASS 5 guns x 8 aim x (8 run x 24 stride + 96 idle) | {cursor} muzzle positions | max error {maxErr:G4} px");
    }
    static void Bat(){
        rig.Wear(0,0,0,0,0,5);
        for(int d=0;d<8;d++)for(int i=0;i<127;i++){
            rig.Pose(D.E,(D)d,false,0,1f/60,10,i,true);
            Validate();
            bool contact=(i>=11&&i<32)||(i>=45&&i<66)||(i>=90&&i<111);
            Assert(GameObject.Views[24].enabled==contact,"contact timing");
            Assert(GameObject.Views[23].enabled==((i>=9&&i<=22)||(i>=43&&i<=56)||(i>=88&&i<=104)),"trail timing");
            rig.Pose(D.E,(D)d,false,0,0,10,i,false);
            Validate(false);
            Assert(!GameObject.Views[24].enabled,"false spark");
        }
        Console.WriteLine($"PASS 8 x 127 stationary bat frames, contact, trail and misses | max tip error {maxErr:G4} px");
        for(int r=0;r<8;r++)for(int d=0;d<8;d++)for(int i=-1;i<127;i++){
            rig.Pose((D)r,(D)d,true,2f/32,1f/60,10,i,false);
            Validate(false);
        }
        Console.WriteLine("PASS 64 x 128 moving bat poses with no hit");
    }
    static void Turns(){
        for(int d=0;d<8;d++)for(int x=0;x<3;x++){
            rig.ResetPose();
            rig.Wear(0,0,0,0,0,4);
            D initial=(D)d, opposite=(D)((d+4)%8);
            bool moving=x!=2;
            var run=x==0?initial:opposite;
            rig.Pose(initial,initial,moving,.05f,1f/60,3,-1,false);
            for(int i=0;i<27;i++){
                rig.Pose(run,opposite,moving,.05f,1f/60,3,-1,false);
                Validate(false);
                Assert(rig.Turning==(i<10),"turn timing");
                if(i<10)Assert(rig.motion==(x==1?Rig.Motion.TurnBoth:Rig.Motion.TurnAim),"turn selection");
                if(i==10){
                    rig.Pose(run,opposite,moving,0,0,0,-1,false);
                    Validate(false);
                    Assert(!rig.Turning,"repeat turn");
                }
            }
        }
        Console.WriteLine("PASS 8 x (turn aim / reverse both / idle reverse), 10 frames, no replay");
    }
    static void Clothes(){
        rig.ResetPose();
        for(int gun=0;gun<6;gun++)for(int h=0;h<4;h++)for(int c=0;c<4;c++)for(int l=0;l<4;l++)
        for(int p=0;p<5;p++)for(int s=0;s<5;s++){
            rig.Wear(h,c,l,p,s,gun);
            rig.Pose(D.E,D.NE,true,0,0,10,90,true);
            Validate(false);
            Assert(rig.Sample==(gun==5?90:0),"dressing affected pose");
        }
        Console.WriteLine("PASS 9,600 loadouts on fixed gait / bat contact including hidden pack and scarf");
    }
    public static void Run(){
        Invoke("Awake");
        rig.muzzleMarker=new GameObject("Muzzle").transform; rig.muzzleMarker.SetParent(rig.transform,false);
        GunMatrix(); Bat(); Turns(); Clothes();
        Assert(reference.Length==cursor,"missing checks");
        Console.WriteLine($"PASS {total} C# rig evaluations in offline engine adapter. Not Unity Play Mode.");
        UnityEngine.Object.Destroy(rig.gameObject);
    }
}
