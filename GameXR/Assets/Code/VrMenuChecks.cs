using System;
using UnityEngine;

public sealed partial class Chime
{
    // Synchronous Touch probe. Start on Title, leave the same chapter in Play
    // for the remaining VR checks. The host owns the Play -> Pause edge.
    bool VrMenuChecks()
    {
        if(!test||mode!=Mode.Title||changing||vrStartOnArrival){
            Debug.Log("AUDIT VR MENUS ok=False reason=requires-test-title");
            return false;
        }
        var input=(vr.move,vr.a,vr.b,vr.menu,vr.holdA,vr.holdB,vr.holdMenu);
        var options=(vrComfort,vrSmoothTurn,vrTurnStep,master,music,mix,vrMenuEdited);
        float resolution=vrResolution;
        int chapter=Chapter.Level,open=Chapter.MaxLevel,checks=0,ticks=0;
        string stage="title";
        const float step=1f/90f;
        void Require(bool ok,string what){
            if(!ok)throw new InvalidOperationException(what);
            checks++;
        }
        void Expect(Mode state,VrLeaf leaf,int row){
            Require(mode==state&&vrLeaf==leaf&&vrRow==row,$"expected {state}/{leaf}/{row}");
        }
        void Tick(float x=0,float y=0,bool a=false,bool b=false,bool menu=false){
            // Do not advance an unexpected chapter hand-off or confirm a
            // destructive choice, even if an earlier input was misrouted.
            if(vrLeaf==VrLeaf.Passage)
                Require(mode==Mode.Title&&vrTargetChapter==chapter,"unexpected destination");
            if(a&&vrLeaf==VrLeaf.Confirm)Require(vrRow==0,"unsafe confirmation");
            vr.move=new Vector2(x,y);
            vr.a=vr.holdA=a;vr.b=vr.holdB=b;vr.menu=vr.holdMenu=menu;
            VrMenuTick(step);ticks++;
        }
        void Stick(int x,int y){Tick(x,y);Tick();}
        void Down()=>Stick(0,-1);
        void Up()=>Stick(0,1);
        void Accept(){
            if(vr.holdA)Tick();
            Tick(a:true);
        }
        void Back()=>Tick(b:true);
        void At(VrLeaf leaf,int row)=>Expect(Mode.Title,leaf,row);
        try{
            Tick();At(VrLeaf.Root,0);
            Tick(.19f,-.21f);Tick();At(VrLeaf.Root,0);
            Up();At(VrLeaf.Root,5);
            Accept();At(VrLeaf.Confirm,0);
            Require(vrDecision==VrDecision.Quit,"quit prompt");
            Down();At(VrLeaf.Confirm,1);Back();At(VrLeaf.Root,5);
            Down();At(VrLeaf.Root,0);

            stage="chapters";
            Down();Accept();At(VrLeaf.Chapters,chapter-1);
            Stick(1,0);At(VrLeaf.Chapters,chapter-1);Require(vrCycle==(Chapter.Variant+1)%5,"cycle right");
            Stick(-1,0);At(VrLeaf.Chapters,chapter-1);Require(vrCycle==Chapter.Variant,"cycle left");
            if(open<3){
                for(int i=0;i<3&&vrRow!=open;i++)Down();
                At(VrLeaf.Chapters,open);
                Accept();At(VrLeaf.Chapters,open);
                Require(vrNoteTime>0,"locked chapter hint");
            }
            Back();At(VrLeaf.Root,1);

            stage="guide";
            Down();At(VrLeaf.Root,2);
            Tick(0,-1,a:true);At(VrLeaf.Guide,0);
            Tick(0,-1);At(VrLeaf.Guide,0);Tick();
            Stick(-1,0);At(VrLeaf.Guide,2);
            Stick(1,0);At(VrLeaf.Guide,0);
            Accept();At(VrLeaf.Guide,1);
            Down();At(VrLeaf.Guide,2);
            Accept();At(VrLeaf.Root,2);

            stage="options";
            Down();Accept();At(VrLeaf.Options,0);
            bool original=vrComfort;
            Tick(1);Require(vrComfort!=original&&vrValues[0]==(vrComfort?"Вкл.":"Выкл."),"comfort toggle");
            for(int i=0;i<43;i++)Tick(1);
            Require(vrComfort!=original,"held toggle repeated");
            Tick();Accept();Require(vrComfort==original,"comfort restore");
            Down();At(VrLeaf.Options,1);
            if(!vrSmoothTurn)Accept();
            Require(vrSmoothTurn,"smooth turn");
            float angle=vrTurnStep;
            Down();Stick(1,0);
            Require(vrTurnStep==angle&&vrNoteTime>0,"disabled step");
            Up();Accept();Require(!vrSmoothTurn,"snap turn");
            Down();int side=angle>=60?-1:1;
            Stick(side,0);Require(vrTurnStep==Mathf.Clamp(angle+15*side,15,60),"turn step");
            Stick(-side,0);Down();At(VrLeaf.Options,3);
            side=resolution>=1.25f?-1:1;
            Stick(side,0);
            Require(Mathf.Abs(vrResolution-(Mathf.RoundToInt(resolution*10)+side)*.1f)<.001f,"render scale");
            Stick(-side,0);
            for(int i=4;i<=6;i++){
                Down();At(VrLeaf.Options,i);
                float ValueNow()=>i==4?master:i==5?music:mix;
                float old=ValueNow();
                side=old>.94f?-1:1;
                Stick(side,0);
                Require(Mathf.Abs(ValueNow()-(Mathf.RoundToInt(old*100)+5*side)*.01f)<.001f,"volume "+i);
                Stick(-side,0);
            }
            Down();At(VrLeaf.Options,7);Accept();At(VrLeaf.Root,3);

            stage="start";
            Up();Up();Up();At(VrLeaf.Root,0);
            Accept();At(VrLeaf.Passage,0);
            Require(vrTargetChapter==chapter,"start target");
            for(int i=0;i<72&&mode==Mode.Title;i++)Tick();
            Require(mode==Mode.Play&&starts&&!changing,"start");
            Expect(Mode.Play,VrLeaf.Root,0);
            Require(!vrMenuFresh&&!vrStartOnArrival&&vrTargetChapter==0,"passage not consumed");

            stage="map";
            Pause(true);Tick(y:-1,menu:true);Expect(Mode.Pause,VrLeaf.Root,0);
            Tick(y:-1);Expect(Mode.Pause,VrLeaf.Root,0);
            Tick();
            Down();Accept();Expect(Mode.Pause,VrLeaf.Map,0);
            Down();Back();Expect(Mode.Pause,VrLeaf.Root,1);
            Accept();Expect(Mode.Pause,VrLeaf.Map,0);
            Accept();Expect(Mode.Pause,VrLeaf.Root,1);
            Down();Accept();Expect(Mode.Pause,VrLeaf.Guide,0);
            Back();Expect(Mode.Pause,VrLeaf.Root,2);
            Down();Accept();Expect(Mode.Pause,VrLeaf.Options,0);
            Back();Expect(Mode.Pause,VrLeaf.Root,3);

            stage="resume";
            Down();Down();Accept();Expect(Mode.Pause,VrLeaf.Confirm,0);
            Require(vrDecision==VrDecision.Restart,"restart prompt");
            Accept();Expect(Mode.Pause,VrLeaf.Root,5);
            Down();Down();Expect(Mode.Pause,VrLeaf.Root,0);
            Accept();Require(mode==Mode.Play&&!vrMenuFresh,"resume A");
            Pause(true);Tick();Back();Require(mode==Mode.Play,"resume B");
            Pause(true);Tick();Tick(menu:true);Require(mode==Mode.Play,"resume Menu");
            Require(!changing&&!vrStartOnArrival&&Chapter.Level==chapter&&Chapter.MaxLevel==open,"chapter changed");
            Debug.Log($"AUDIT VR MENUS ok=True checks={checks} ticks={ticks} chapter={chapter} open={open}");
            return true;
        }
        catch(Exception ex){
            Debug.Log($"AUDIT VR MENUS ok=False stage={stage} at={mode}/{vrLeaf}/{vrRow} tick={ticks} reason={ex.Message}");
            return false;
        }
        finally{
            (vr.move,vr.a,vr.b,vr.menu,vr.holdA,vr.holdB,vr.holdMenu)=input;
            (vrComfort,vrSmoothTurn,vrTurnStep,master,music,mix,vrMenuEdited)=options;
            if(Mathf.Abs(vrResolution-resolution)>.00001f)VrChangeResolution(resolution);
            VrRefreshValues();
        }
    }
}
