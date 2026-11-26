using UnityEngine;

/// <summary>Samples the original rig and aims a fixed-length arm; never translates a wrist bone.</summary>
public sealed class ResultFinaleMotion
{
    private readonly ResultGhostFinalePreview owner;
    private readonly Transform[] rig;
    private readonly Vector3[] positions, scales;
    private readonly Quaternion[] rotations;
    private readonly Transform upperArm, forearm, thumb, fingerTip, thumbTip;
    private readonly Transform restingUpper, restingForearm, head, belly;
    private readonly Transform otherThumb, otherFingerTip, otherThumbTip;
    private readonly Vector3 homeCamera;
    public float ArmLengthError { get; private set; }
    public float ElbowBend { get; private set; }

    // 初期のボーン姿勢を保存する。毎回この姿勢に戻してから時刻に応じた動きを適用する。
    public ResultFinaleMotion(ResultGhostFinalePreview owner)
    {
        this.owner = owner;
        homeCamera = owner.StageLocalPoint(owner.previewCamera.transform.position);
        rig = owner.body.GetComponentsInChildren<Transform>(true);
        positions = new Vector3[rig.Length]; scales = new Vector3[rig.Length]; rotations = new Quaternion[rig.Length];
        for (int i = 0; i < rig.Length; i++)
        {
            positions[i] = rig[i].localPosition; scales[i] = rig[i].localScale; rotations[i] = rig[i].localRotation;
        }
        forearm = owner.strikingHand.parent;
        upperArm = forearm.parent;
        thumb = Find("ボーン.001_L.005");
        fingerTip = Find("ボーン.001_L.004_end");
        thumbTip = Find("ボーン.001_L.006_end");
        restingForearm = owner.idleHand.parent;
        restingUpper = restingForearm.parent;
        otherThumb = Find("ボーン.001_R.005");
        otherFingerTip = Find("ボーン.001_R.004_end");
        otherThumbTip = Find("ボーン.001_R.006_end");
        head = Find("ボーン");
        belly = Find("ボーン.002");
    }

    private Transform Find(string name)
    {
        foreach (Transform t in rig) if (t.name == name) return t;
        throw new System.InvalidOperationException($"Finale rig is missing {name}");
    }

    // 巨大化・両手の振り上げ・振り下ろし・カメラの反動を同じ時刻から計算する。
    public void Evaluate(float time, float scale, float pulse)
    {
        for (int i = 0; i < rig.Length; i++)
        {
            rig[i].localPosition = positions[i]; rig[i].localRotation = rotations[i]; rig[i].localScale = scales[i];
        }
        Transform root = owner.ghostRoot;
        float lift = Ease((time - owner.LiftStart) / owner.liftDuration);
        float slamStart = owner.ImpactTime - owner.slamDuration;
        float slam = Mathf.Clamp01((time - slamStart) / owner.slamDuration);
        float attack = Mathf.Pow(slam, 2.4f);
        float afterHit = time - owner.ImpactTime;
        float finalPulse = time >= owner.CollectionEnd && owner.AbsorbedCount > 0
            ? Mathf.Sin(Mathf.Clamp01((time - owner.CollectionEnd) / .38f) * Mathf.PI) * 0.15f : 0;
        float swell = Mathf.Min(pulse * 1.7f, 0.12f) + finalPulse;
        root.localScale = new Vector3(scale + swell, scale - swell * 0.35f, scale + swell);
        Vector3 rootPoint = new(0, 2.1f + (scale - 1) * 1.05f + Mathf.Sin(time * 1.7f) * 0.05f * (1-lift), 5);
        root.position = owner.StagePoint(rootPoint);
        float notice = Ease((time-owner.CollectionEnd)/owner.growthDuration);
        root.rotation = owner.StageRotation * Quaternion.Euler(5f*lift-18f*attack, 9f*(1-notice), 0);

        Camera camera = owner.previewCamera;
        // 吸収中は成長に合わせて視野を広げる。後退しすぎると手前の墓が画面を遮る。
        Vector3 collectionCamera = homeCamera;
        if (owner.inGameWorld)
            collectionCamera += new Vector3(0,(scale-1)*1.2f,
                -Mathf.Max(0,scale-1)*.7f-Mathf.Max(0,scale-3.1f)*1.6f);
        Vector3 cameraPosition = owner.StagePoint(Vector3.Lerp(collectionCamera, new Vector3(0, 1.15f+scale*.15f, 5-(1.8f+scale*1.25f)), lift));
        Vector3 lookAt = owner.StagePoint(new Vector3(0, rootPoint.y + scale * .9f, 5));
        Quaternion cameraRotation = Quaternion.LookRotation(lookAt - cameraPosition, Vector3.up);
        camera.transform.SetPositionAndRotation(cameraPosition, cameraRotation);
        float collectionFov = owner.inGameWorld ? Mathf.Min(78,52 + Mathf.Max(0,scale-1)*10) : 52;
        camera.fieldOfView = Mathf.Lerp(collectionFov, 72, lift) + 2f * attack;

        if (time < owner.LiftStart)
            owner.idleClip.SampleAnimation(owner.body.gameObject, Mathf.Min(time, owner.CollectionEnd) % owner.idleClip.length);
        else
            owner.attackClip.SampleAnimation(owner.body.gameObject, owner.attackClip.length * 0.35f * lift);

        // Widen the torso branch only; the shoulder/arm hierarchy keeps its original proportions.
        float fullness=Mathf.Clamp01((scale-1)/Mathf.Max(.1f,owner.maximumGhostScale-1));
        belly.localScale=Vector3.Scale(belly.localScale,new Vector3(1+fullness*.3f,1,1+fullness*.13f));
        Quaternion facePlayer=Quaternion.FromToRotation(head.forward,(cameraPosition-head.position).normalized);
        head.rotation=Quaternion.Slerp(Quaternion.identity,facePlayer,notice*.85f)*head.rotation;

        float reach=Vector3.Distance(upperArm.position,forearm.position)+Vector3.Distance(forearm.position,owner.strikingHand.position);
        // Both hands and the upper body land as one heavy beat. The top pose stays still during anticipation.
        Vector3 hitCenter=camera.transform.TransformPoint(new Vector3(0,-.12f,1.05f));
        Vector3 shoulderCenter=(upperArm.position+restingUpper.position)*.5f;
        Vector3 landingShoulders=hitCenter+camera.transform.forward*reach*.94f+camera.transform.up*reach*.28f;
        root.position+=(landingShoulders-shoulderCenter)*attack;
        ArmLengthError=0;
        ElbowBend=0;
        if(lift>0)
        {
            PoseHand(upperArm,forearm,owner.strikingHand,thumb,fingerTip,thumbTip,1,lift,attack,slam,camera);
            PoseHand(restingUpper,restingForearm,owner.idleHand,otherThumb,otherFingerTip,otherThumbTip,-1,lift,attack,slam,camera);
        }
        // A short pose hold at contact, then a single damped recoil. No global timeScale changes.
        float recoilTime = Mathf.Max(0,afterHit-.08f);
        float shake = afterHit >= .08f ? Mathf.Exp(-recoilTime * 11f) * 0.16f : 0;
        camera.transform.position += camera.transform.right * Mathf.Sin(afterHit * 93f) * shake
            + camera.transform.up * (Mathf.Cos(afterHit * 71f) * shake - Ease(recoilTime/.18f) * .5f);
        camera.transform.rotation *= Quaternion.Euler(0, 0, Mathf.Sin(afterHit * 81f) * shake * 11);
    }

    // 左右それぞれの腕を、溜めの姿勢からカメラ前の着地点へ向ける。
    private void PoseHand(Transform upper,Transform elbow,Transform wrist,Transform thumbBone,
        Transform fingers,Transform thumbEnd,float side,float lift,float attack,float slam,Camera camera)
    {
        float a=Vector3.Distance(upper.position,elbow.position), b=Vector3.Distance(elbow.position,wrist.position);
        float reach=a+b;
        Vector3 raisedDirection=(Vector3.up*.93f+camera.transform.right*side*.32f).normalized;
        Vector3 hit=camera.transform.TransformPoint(new Vector3(side*.48f,-.12f,1.05f));
        // Interpolate the shoulder angle on a fixed-radius arc. A straight chord would fold the elbow mid-swing.
        Vector3 direction=Vector3.Slerp(raisedDirection,(hit-upper.position).normalized,attack).normalized;
        Vector3 target=upper.position+direction*reach*.992f;
        SolveArm(upper,elbow,wrist,Vector3.Lerp(wrist.position,target,lift),camera.transform.right*side);
        float handScale=1+.15f*lift+.12f*attack;
        wrist.localScale*=handScale;thumbBone.localScale*=handScale;
        Vector3 along=(fingers.position+thumbEnd.position)*.5f-wrist.position;
        Vector3 normal=Vector3.Cross(along,thumbEnd.position-fingers.position).normalized;
        if(Vector3.Dot(normal,-camera.transform.forward)<0)normal=-normal;
        Quaternion facing=Quaternion.LookRotation(camera.transform.up+camera.transform.right*side*.2f,
            -camera.transform.forward+camera.transform.right*side*.2f)
            *Quaternion.Inverse(Quaternion.LookRotation(along,normal));
        Quaternion correction=Quaternion.Slerp(Quaternion.identity,facing,lift);
        wrist.rotation=correction*wrist.rotation;thumbBone.rotation=correction*thumbBone.rotation;
        ArmLengthError=Mathf.Max(ArmLengthError,Mathf.Abs(Vector3.Distance(upper.position,elbow.position)-a),
            Mathf.Abs(Vector3.Distance(elbow.position,wrist.position)-b));
        ElbowBend=Mathf.Max(ElbowBend,Vector3.Angle(elbow.position-upper.position,wrist.position-elbow.position));
    }

    // 上腕と前腕の長さを保つ2本骨のIK。手首を引き伸ばさず、肘が曲がる方向も指定する。
    private static void SolveArm(Transform upperArm, Transform forearm, Transform wrist, Vector3 desired, Vector3 pole)
    {
        Vector3 shoulder = upperArm.position;
        float a = Vector3.Distance(shoulder, forearm.position);
        float b = Vector3.Distance(forearm.position, wrist.position);
        Vector3 direction = (desired - shoulder).normalized;
        float distance = Mathf.Clamp(Vector3.Distance(desired, shoulder), Mathf.Abs(a-b) + 0.001f, (a+b) * 0.995f);
        Vector3 bend = Vector3.ProjectOnPlane(pole, direction).normalized;
        float adjacent = (a*a + distance*distance - b*b) / (2 * distance);
        float height = Mathf.Sqrt(Mathf.Max(0, a*a - adjacent*adjacent));
        Vector3 elbow = shoulder + direction * adjacent + bend * height;
        upperArm.rotation = Quaternion.FromToRotation(forearm.position - shoulder, elbow - shoulder) * upperArm.rotation;
        forearm.rotation = Quaternion.FromToRotation(wrist.position - forearm.position,
            shoulder + direction * distance - forearm.position) * forearm.rotation;
    }

    private static float Ease(float value) => Mathf.SmoothStep(0, 1, Mathf.Clamp01(value));
}
