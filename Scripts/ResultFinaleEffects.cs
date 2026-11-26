using UnityEngine;

/// <summary>Time-sampled effects remain stable when the preview is paused or scrubbed.</summary>
public sealed class ResultFinaleEffects : MonoBehaviour
{
    public Material ribbonMaterial, particleMaterial, iconMaterial, fogMaterial;
    public AudioClip impactClip;
    private ResultGhostFinalePreview owner;
    private LineRenderer[] trails, rings, streaks;
    private ParticleSystem particles;
    private ParticleSystem groundFog;
    private readonly ParticleSystem.Particle[] fogPoints = new ParticleSystem.Particle[16];
    private readonly ParticleSystem.Particle[] points = new ParticleSystem.Particle[512];
    private AudioSource sound;
    private AudioClip chargeSound, swingSound;
    private float previousTime;
    private LineRenderer[] swingArcs, impactRings;
    private Renderer rimRenderer;
    private MaterialPropertyBlock rimProperties;
    private Light moonlight, faceFill;
    private Transform head;
    private float moonIntensity, faceIntensity;
    private readonly Color[] colors = { new(.2f,.75f,1f), new(1f,.55f,.12f), new(1f,.2f,.55f) };

    // 線・粒子・音源を準備する。以降は生成済みの要素を使い回して演出を更新する。
    public void Initialize(ResultGhostFinalePreview preview)
    {
        owner = preview;
        rimProperties = new MaterialPropertyBlock();
        trails = Lines("Absorption trail", 60, 20, .12f);
        rings = Lines("Energy wave", 6, 65, .055f);
        streaks = Lines("Impact streak", 18, 2, .035f);
        swingArcs = Lines("Hand swing ribbon", 6, 24, .16f);
        impactRings = Lines("Contact shockwave", 2, 65, .09f);
        foreach(var renderer in owner.body.GetComponentsInChildren<Renderer>(true))
            if(renderer.name=="Ghost Rim Overlay") rimRenderer=renderer;
        foreach(var bone in owner.body.GetComponentsInChildren<Transform>(true))
            if(bone.name=="ボーン")head=bone;
        moonlight=GameObject.Find("Moonlight")?.GetComponent<Light>();
        faceFill=GameObject.Find("Finale Face Fill")?.GetComponent<Light>();
        if(moonlight!=null)moonIntensity=moonlight.intensity;
        if(faceFill!=null)faceIntensity=faceFill.intensity;
        particles = new GameObject("Arrival sparks and spirit motes").AddComponent<ParticleSystem>();
        particles.transform.SetParent(transform, false);
        var main = particles.main; main.playOnAwake=false; main.maxParticles=512; main.simulationSpace=ParticleSystemSimulationSpace.World;
        var emission=particles.emission; emission.enabled=false;
        particles.Stop(true,ParticleSystemStopBehavior.StopEmittingAndClear);
        particles.GetComponent<ParticleSystemRenderer>().sharedMaterial=particleMaterial;
        groundFog=new GameObject("Low drifting mist").AddComponent<ParticleSystem>();
        groundFog.transform.SetParent(transform,false);
        var fogMain=groundFog.main;fogMain.playOnAwake=false;fogMain.maxParticles=16;
        fogMain.startSize3D=true;fogMain.simulationSpace=ParticleSystemSimulationSpace.World;
        var fogEmission=groundFog.emission;fogEmission.enabled=false;
        groundFog.Stop(true,ParticleSystemStopBehavior.StopEmittingAndClear);
        groundFog.GetComponent<ParticleSystemRenderer>().sharedMaterial=fogMaterial;
        sound=gameObject.AddComponent<AudioSource>(); sound.playOnAwake=false; sound.spatialBlend=0; sound.volume=.38f;
        chargeSound=Tone("Preview rising charge",.8f,false);
        swingSound=Tone("Preview swing air",.3f,true);
    }

    // 軌跡や衝撃波用の線をまとめて生成し、使用するまで非表示にしておく。
    private LineRenderer[] Lines(string label,int count,int vertices,float width)
    {
        var result=new LineRenderer[count];
        for(int i=0;i<count;i++)
        {
            var line=new GameObject(label+" "+i).AddComponent<LineRenderer>(); line.transform.SetParent(transform,false);
            line.sharedMaterial=ribbonMaterial; line.positionCount=vertices; line.widthMultiplier=width;
            line.useWorldSpace=true; line.numCapVertices=3; line.enabled=false; result[i]=line;
        }
        return result;
    }

    public static Vector3 Flight(Vector3 start,Vector3 target,int kind,float u) => Flight(start,target,kind,u,Quaternion.identity);

    // アイコンと光の軌跡で共有する飛行経路。曲線に螺旋の揺れを加え、Stageの向きにも合わせる。
    public static Vector3 Flight(Vector3 start,Vector3 target,int kind,float u,Quaternion orientation)
    {
        u=Mathf.Clamp01(u); float e=u*u;
        Vector3 control=(start+target)*.5f+orientation*new Vector3((kind-1)*.65f,1.5f,-.8f);
        Vector3 path=(1-e)*(1-e)*start+2*(1-e)*e*control+e*e*target;
        float swirl=Mathf.Sin(u*Mathf.PI)*u*.85f;
        return path+orientation*new Vector3(Mathf.Cos(u*11+kind*2)*swirl,Mathf.Sin(u*11+kind*2)*swirl,0);
    }

    // 指定時刻から軌跡・吸収時の光・霧・殴打エフェクトを再現する。
    public void Evaluate(float time,Vector3 target,float scale,float pulse,int total)
    {
        if(trails==null)return;
        int index=0, count=0;
        Color arrivalColor=Color.black; float arrivalWeight=0;
        for(int token=0;token<owner.TokenCount;token++)
        {
            int kind=owner.TokenKind(token);
            float start=owner.TokenStart(token);
            float u=(time-start)/owner.flightDuration;
            var line=trails[index++]; line.enabled=u>0&&u<1.23f;
            if(line.enabled)
            {
                Color color=colors[kind]*2.4f; color.a=Mathf.Clamp01((1.23f-u)*5);
                line.widthMultiplier=.09f+.1f*Mathf.Clamp01(u);
                line.startColor=new Color(color.r,color.g,color.b,0); line.endColor=color;
                for(int v=0;v<20;v++) line.SetPosition(v,Flight(owner.launchPoints[kind].position,target,kind,Mathf.Lerp(Mathf.Max(0,u-.28f),Mathf.Min(1,u),v/19f),owner.StageRotation));
            }
            float age=time-start-owner.flightDuration;
            if(age>=0&&age<.42f)
            {
                float weight=Mathf.Exp(-age*13);
                arrivalColor+=colors[kind]*weight; arrivalWeight+=weight;
                Add(ref count,target,colors[kind]*2.2f,.32f*weight);
                for(int n=0;n<12;n++)
                {
                    float angle=n*2.399f+index;
                    Vector3 dir=new Vector3(Mathf.Cos(angle),Mathf.Sin(angle),Mathf.Sin(n*7)).normalized;
                    Add(ref count,target+dir*age*3.2f,colors[kind]*2,.095f*(1-age/.42f));
                }
            }
        }
        for(int i=index;i<trails.Length;i++)trails[i].enabled=false;
        float after=time-owner.ImpactTime;
        float swingStartTime=owner.ImpactTime-owner.slamDuration;
        float energyFade=1-Mathf.Clamp01((time-swingStartTime)/.055f);
        float charge=Mathf.Clamp01((time-owner.LiftStart)/owner.liftDuration);
        float anticipation=Mathf.Clamp01((time-owner.LiftStart-owner.liftDuration)/Mathf.Max(.01f,owner.anticipationDuration));
        float settle=Mathf.SmoothStep(0,1,Mathf.Clamp01((time-owner.CollectionEnd)/owner.growthDuration));
        Color energy=arrivalWeight>.01f?arrivalColor/arrivalWeight:new Color(.65f,.28f,1);
        owner.ghostLight.color=energy;
        if(rimRenderer!=null)
        {
            rimProperties.SetColor("_Tint",new Color(energy.r*1.4f,energy.g*1.4f,energy.b*1.4f,
                .2f+Mathf.Min(arrivalWeight*.25f,.35f)+anticipation*.2f));
            rimRenderer.SetPropertyBlock(rimProperties);
        }
        if(moonlight!=null)moonlight.intensity=moonIntensity*Mathf.Lerp(1,.55f,settle);
        if(faceFill!=null)
        {
            faceFill.intensity=faceIntensity*Mathf.Lerp(1,1.2f,settle);
            if(head!=null)faceFill.transform.position=head.position-owner.previewCamera.transform.forward*2
                +owner.previewCamera.transform.right*.8f+Vector3.up*.35f;
        }
        for(int i=0;i<45;i++)
        {
            float angle=i*2.399f+time*.18f;
            Vector3 pos=new Vector3(Mathf.Cos(angle)*(2+i%7),.3f+Mathf.Repeat(i*.37f+time*.13f,4),5+Mathf.Sin(angle)*(2+i%7));
            Add(ref count,owner.StagePoint(pos),new Color(.25f,.5f,1,.35f),.025f+i%3*.015f);
        }
        if(charge>0&&energyFade>0)for(int i=0;i<40;i++)
        {
            float a=i*2.399f+time*1.4f;
            float height=Mathf.Repeat(i*.13f+time*.65f,2.5f);
            Vector3 pos=owner.ghostRoot.position+new Vector3(Mathf.Cos(a)*scale*.8f,height-.7f,Mathf.Sin(a)*scale*.8f);
            float travel=Mathf.Repeat(i*.137f+time*.9f,1);
            Vector3 hand=i%2==0?owner.strikingHand.position:owner.idleHand.position;
            pos=Vector3.Lerp(pos,hand,travel*anticipation);
            pos+=owner.previewCamera.transform.forward*scale*.55f;
            Add(ref count,pos,new Color(.7f,.35f,1,charge*.65f*energyFade),.04f+anticipation*.025f);
        }
        for(int i=0;i<rings.Length;i++)
        {
            var line=rings[i]; bool ground=i<2;
            float age=time-owner.CollectionEnd-i*.16f;
            float alpha=ground?Mathf.Clamp01(1-age/.9f)*(age>=0&&total>0?1:0):Mathf.Clamp01(charge)*energyFade;
            line.enabled=alpha>.001f;
            Color color=new Color(.45f,.25f,1,alpha*.55f); line.startColor=line.endColor=color;
            float radius=ground?(.7f+Mathf.Max(0,age)*6):scale*(.6f+(i-2)*.12f);
            Vector3 center=ground?owner.StagePoint(new Vector3(0,.06f+i*.02f,5)):owner.ghostRoot.position;
            for(int v=0;v<65;v++)
            {
                float a=v/64f*Mathf.PI*2+time*(i%2==0?1:-1);
                float vertical=ground?0:(v/64f-.5f)*scale*1.5f+Mathf.Sin(a+time)*.15f;
                Vector3 orbit=center+new Vector3(Mathf.Cos(a)*radius,vertical,Mathf.Sin(a)*radius);
                Vector3 hand=i%2==0?owner.strikingHand.position:owner.idleHand.position;
                if(!ground)orbit=Vector3.Lerp(orbit,hand+new Vector3(Mathf.Cos(a),Mathf.Sin(a),0)*.45f,anticipation*.65f);
                if(!ground)orbit+=owner.previewCamera.transform.forward*scale*.65f;
                line.SetPosition(v,orbit);
            }
            line.widthMultiplier=ground?.07f:.06f+anticipation*.045f;
        }
        float hitAlpha=after>=0?Mathf.Clamp01(1-after/.28f):Mathf.Clamp01((time-owner.ImpactTime+.045f)/.045f)*.5f;
        for(int i=0;i<streaks.Length;i++)
        {
            var line=streaks[i]; line.enabled=hitAlpha>0;
            float a=i*Mathf.PI*2/streaks.Length; Vector3 dir=new(Mathf.Cos(a),Mathf.Sin(a),0);
            Vector3 center=owner.previewCamera.transform.position+owner.previewCamera.transform.forward*2;
            Vector3 axis=owner.previewCamera.transform.TransformDirection(dir);
            line.SetPosition(0,center+axis*(.9f+Mathf.Max(0,after)*3)); line.SetPosition(1,center+axis*(1.45f+i%3*.3f));
            line.startColor=new Color(.6f,.55f,1,hitAlpha);line.endColor=new Color(.6f,.55f,1,0);
        }
        float swing=Mathf.Clamp01((time-owner.ImpactTime+owner.slamDuration)/owner.slamDuration);
        for(int i=0;i<swingArcs.Length;i++)
        {
            var line=swingArcs[i];line.enabled=swing>0&&after<.05f;
            line.widthMultiplier=.065f;
            line.startColor=new Color(.5f,.25f,1,0);line.endColor=new Color(.8f,.55f,1,.4f);
            for(int v=0;v<24;v++)
            {
                float t=v/23f;
                Vector3 tail=owner.previewCamera.transform.up*((1-t)*(1.5f+swing))
                    +owner.previewCamera.transform.forward*(1-t)*(1-t)*2;
                Vector3 hand=i<3?owner.strikingHand.position:owner.idleHand.position;
                line.SetPosition(v,hand+tail+owner.previewCamera.transform.forward*.4f
                    +owner.previewCamera.transform.right*(i%3-1)*.15f);
            }
        }
        for(int i=0;i<impactRings.Length;i++)
        {
            float age=after-i*.035f;var line=impactRings[i];line.enabled=age>=0&&age<.32f;
            float radius=.2f+Mathf.Max(0,age)*8;
            line.startColor=line.endColor=new Color(.8f,.5f,1,Mathf.Clamp01(1-age/.32f));
            for(int v=0;v<65;v++)
            {
                float a=v/64f*Mathf.PI*2;
                line.SetPosition(v,owner.previewCamera.transform.TransformPoint(new Vector3(Mathf.Cos(a)*radius,Mathf.Sin(a)*radius,1.8f)));
            }
        }
        if(after>=0&&after<.45f)for(int i=0;i<52;i++)
        {
            float angle=i*2.399f;float speed=2.5f+i%7*.4f;
            Vector3 local=new Vector3(Mathf.Cos(angle)*after*speed,Mathf.Sin(angle)*after*speed-after*after*2,1.6f-after*(i%3)*.5f);
            Add(ref count,owner.previewCamera.transform.TransformPoint(local),new Color(.75f,.5f,1,1-after/.45f),.035f+i%4*.015f);
        }
        particles.SetParticles(points,count);
        for(int i=0;i<fogPoints.Length;i++)
            fogPoints[i]=new ParticleSystem.Particle{
                position=owner.StagePoint(new Vector3((i%2==0?-1:1)*(3.2f+Mathf.Sin(time*.12f+i)*1.3f),.3f,i*1.8f-1)),
                startSize3D=new Vector3(5+i%3,.55f,1),startColor=new Color(.21f,.28f,.43f,.16f),remainingLifetime=1,startLifetime=1};
        groundFog.SetParticles(fogPoints,fogPoints.Length);
        if(time<previousTime || owner.Paused) sound.Stop();
        else
        {
            if(previousTime<owner.LiftStart&&time>=owner.LiftStart) sound.PlayOneShot(chargeSound,.35f);
            float swingStart=owner.ImpactTime-owner.slamDuration;
            if(previousTime<swingStart&&time>=swingStart) sound.PlayOneShot(swingSound,.7f);
            if(previousTime<owner.ImpactTime&&time>=owner.ImpactTime&&impactClip!=null) sound.PlayOneShot(impactClip);
        }
        previousTime=time;
    }

    // 試作用の溜め音・風切り音を波形から生成する。
    private static AudioClip Tone(string name,float length,bool noise)
    {
        const int rate=22050; var data=new float[Mathf.CeilToInt(length*rate)];
        var random=new System.Random(47);float phase=0, filtered=0;
        for(int i=0;i<data.Length;i++)
        {
            float u=(float)i/data.Length; phase+=Mathf.Lerp(110,440,u)/rate*Mathf.PI*2;
            filtered=Mathf.Lerp(filtered,(float)random.NextDouble()*2-1,.2f);
            data[i]=(noise?filtered:Mathf.Sin(phase)*.45f+Mathf.Sin(phase*1.5f)*.15f)*Mathf.Sin(u*Mathf.PI)*.5f;
        }
        var clip=AudioClip.Create(name,data.Length,1,rate,false);clip.SetData(data,0);return clip;
    }
    // 実行時に生成した音声クリップを解放する。
    private void OnDestroy()
    {
        if(chargeSound!=null)Destroy(chargeSound);
        if(swingSound!=null)Destroy(swingSound);
    }

    private void Add(ref int count,Vector3 position,Color color,float size)
    {
        if(count>=points.Length)return;
        points[count++]=new ParticleSystem.Particle{position=position,startColor=color,startSize=size,remainingLifetime=1,startLifetime=1};
    }
}
