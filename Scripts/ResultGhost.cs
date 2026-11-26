// AI-ASSISTED START: お化けの待機・登場・本編演出開始を担当します。
using UnityEngine;

/// <summary>
/// ResultGhostFinalePreviewの設定を使い、お化けの配置と登場を制御します。
/// 所有元から生成される補助クラスなので、GameObjectへのアタッチは不要です。
/// </summary>
public sealed class ResultGhost
{
    private readonly ResultGhostFinalePreview owner;

    public ResultGhost(ResultGhostFinalePreview owner)
    {
        this.owner = owner;
    }

    /// <summary>プレイ中のお化けを非表示にし、柵の外の待機位置へ配置します。</summary>
    public void IdleInWorld()
    {
        owner.ghostRoot.gameObject.SetActive(false);
        owner.ghostRoot.localScale = Vector3.one * .65f;
        owner.ghostRoot.position = owner.StagePoint(owner.outsideWaitingPosition);
        owner.ghostRoot.rotation = owner.StageRotation * Quaternion.Euler(0, 9, 0);
    }

    /// <summary>進行率0〜1に合わせて、登場中の位置・大きさ・揺れと予兆を更新します。</summary>
    public void SampleEntrance(float progress, Light entranceLight, ParticleSystem entranceParticles)
    {
        // 時間を内部で進めず、呼び出し元の進行率から同じポーズを再現します。
        float u = Mathf.Clamp01(progress);
        float t = Mathf.SmoothStep(0, 1, u);
        owner.ghostRoot.gameObject.SetActive(true);
        owner.ghostRoot.localScale = Vector3.one * Mathf.Lerp(.02f, .65f, Mathf.SmoothStep(0, 1, Mathf.Clamp01(u / .15f)));
        Vector3 point = Vector3.Lerp(owner.outsideWaitingPosition, new Vector3(0, 1.7325f, 5), t);
        point.y += Mathf.Sin(t * Mathf.PI) * .55f;
        owner.ghostRoot.position = owner.StagePoint(point);
        owner.ghostRoot.rotation = owner.StageRotation * Quaternion.Euler(0, 9, Mathf.Sin(t * Mathf.PI * 2) * 5);
        owner.idleClip.SampleAnimation(owner.body.gameObject, u * owner.entranceDuration % owner.idleClip.length);

        // お化けが近づいたら、柵の外に残った予兆の光と粒子を収束させます。
        if (entranceLight != null) entranceLight.intensity = 4 * (1 - Mathf.Clamp01(u * 2));
        if (entranceParticles != null && u > .25f && entranceParticles.isEmitting)
            entranceParticles.Stop(false, ParticleSystemStopBehavior.StopEmitting);
    }

    /// <summary>登場を終了し、本編カメラと実際の行動回数で吸収・巨大化・攻撃を開始します。</summary>
    public void BeginWorldFinale(Camera camera, int graves, int decorations, int ghosts, System.Action completed)
    {
        owner.previewCamera = camera;
        owner.FinishEntrance();
        owner.ghostRoot.gameObject.SetActive(true);
        Application.runInBackground = true;
        owner.ConfigureForGame(graves, decorations, ghosts, completed);
        owner.idleClip.SampleAnimation(owner.body.gameObject, 0);
        InitializeWorldFinaleMotion();

        // 本編用の照明・画面効果を有効にしてから、演出の表示と再生を開始します。
        foreach (var light in owner.stageSpace.GetComponentsInChildren<Light>(true)) light.enabled = true;
        foreach (var volume in owner.stageSpace.GetComponentsInChildren<UnityEngine.Rendering.Volume>(true)) volume.weight = 1;
        camera.allowHDR = true;
        var cameraData = camera.GetComponent<UnityEngine.Rendering.Universal.UniversalAdditionalCameraData>();
        if (cameraData != null) cameraData.renderPostProcessing = true;
        if (owner.effects != null) owner.effects.Initialize(owner);
        owner.ActivateWorldFinale();
    }

    /// <summary>待機ポーズ適用後の姿勢を基準にモーションを生成し、再生担当へ渡します。</summary>
    private void InitializeWorldFinaleMotion()
    {
        // カメラと待機ポーズの設定後に生成し、以降の動きの基準を保存します。
        owner.SetWorldFinaleMotion(new ResultFinaleMotion(owner));
    }
}
// AI-ASSISTED END
