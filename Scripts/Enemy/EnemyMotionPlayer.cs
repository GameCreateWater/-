using UnityEngine;
using UnityEngine.Animations;
using UnityEngine.Playables;

/// <summary>EnemySpawnTableで指定された敵モーションを状態に応じて再生します。</summary>
public sealed class EnemyMotionPlayer : MonoBehaviour
{
    private AnimationClip walkMotion;
    private AnimationClip attackMotion;
    private AnimationClip ascendMotion;
    private Animator animator;
    private PlayableGraph graph;
    private AnimationClipPlayable currentPlayable;
    private bool returnToWalk;
    private float returnToWalkAt;

    public float AscendDuration => ascendMotion != null ? ascendMotion.length : 0f;

    public void Configure(
        Avatar targetAvatar,
        AnimationClip walk,
        AnimationClip attack,
        AnimationClip ascend)
    {
        walkMotion = walk;
        attackMotion = attack;
        ascendMotion = ascend;

        animator = FindOrCreateModelAnimator();

        if (targetAvatar != null)
            animator.avatar = targetAvatar;
        animator.enabled = true;
        animator.applyRootMotion = false;
        animator.cullingMode = AnimatorCullingMode.AlwaysAnimate;
        animator.updateMode = AnimatorUpdateMode.Normal;
        animator.Rebind();
        animator.Update(0f);

        PlayWalk();
    }

    private Animator FindOrCreateModelAnimator()
    {
        // AnimatorはAI用ルートではなく、実際のボーンを含むモデルルートに置きます。
        // 衣装のRendererが先に見つかるPrefabでも、rootBoneから本体モデルを特定します。
        SkinnedMeshRenderer skinnedRenderer = GetComponentInChildren<SkinnedMeshRenderer>(true);
        if (skinnedRenderer != null)
        {
            Transform modelRoot = skinnedRenderer.rootBone != null
                ? skinnedRenderer.rootBone
                : skinnedRenderer.transform;

            while (modelRoot.parent != null && modelRoot.parent != transform)
                modelRoot = modelRoot.parent;

            Animator modelAnimator = modelRoot.GetComponent<Animator>();
            return modelAnimator != null ? modelAnimator : modelRoot.gameObject.AddComponent<Animator>();
        }

        Animator existingAnimator = GetComponentInChildren<Animator>(true);
        if (existingAnimator != null)
            return existingAnimator;

        return gameObject.AddComponent<Animator>();
    }

    private void Update()
    {
        if (returnToWalk && Time.time >= returnToWalkAt)
            PlayWalk();

        if (currentPlayable.IsValid() && currentPlayable.GetAnimationClip() != null &&
            currentPlayable.GetAnimationClip() == walkMotion && walkMotion.length > 0f &&
            currentPlayable.GetTime() >= walkMotion.length)
        {
            currentPlayable.SetTime(currentPlayable.GetTime() % walkMotion.length);
        }
    }

    public void PlayWalk()
    {
        returnToWalk = false;
        PlayClip(walkMotion);
    }

    public void PlayAttack()
    {
        if (attackMotion == null)
            return;

        PlayClip(attackMotion);
        returnToWalk = true;
        returnToWalkAt = Time.time + Mathf.Max(0.01f, attackMotion.length);
    }

    public void PlayAscend()
    {
        returnToWalk = false;
        PlayClip(ascendMotion);
    }

    private void PlayClip(AnimationClip clip)
    {
        if (clip == null || animator == null)
            return;

        if (graph.IsValid())
            graph.Destroy();

        graph = PlayableGraph.Create($"{name} Enemy Motion");
        graph.SetTimeUpdateMode(DirectorUpdateMode.GameTime);
        AnimationPlayableOutput output =
            AnimationPlayableOutput.Create(graph, "Enemy Motion", animator);
        currentPlayable = AnimationClipPlayable.Create(graph, clip);
        currentPlayable.SetApplyFootIK(false);
        output.SetSourcePlayable(currentPlayable);
        graph.Play();
    }

    private void OnDestroy()
    {
        if (graph.IsValid())
            graph.Destroy();
    }
}
