using System.Collections.Generic;
using UnityEngine;
using UnityEngine.Animations;
using UnityEngine.Playables;

/// <summary>FBX内のAnimationClipをAnimator Controllerなしで確認するためのプレビュー。</summary>
[RequireComponent(typeof(Animator))]
public sealed class GhostAnimationPreview : MonoBehaviour
{
    [SerializeField] private AnimationClip[] clips;
    [SerializeField] private int initialClip;

    private PlayableGraph graph;
    private AnimationClipPlayable playable;
    private int currentIndex = -1;

    private void Start()
    {
        if (clips == null || clips.Length == 0)
            return;

        graph = PlayableGraph.Create("Ghost Animation Preview");
        graph.SetTimeUpdateMode(DirectorUpdateMode.GameTime);
        AnimationPlayableOutput.Create(graph, "Ghost", GetComponent<Animator>());
        Play(Mathf.Clamp(initialClip, 0, clips.Length - 1));
    }

    private void Update()
    {
        if (Input.GetKeyDown(KeyCode.Alpha1)) Play(0);
        if (Input.GetKeyDown(KeyCode.Alpha2)) Play(1);
        if (Input.GetKeyDown(KeyCode.Alpha3)) Play(2);
        if (Input.GetKeyDown(KeyCode.Space) && currentIndex >= 0) Play(currentIndex);
    }

    private void OnGUI()
    {
        const float width = 360f;
        GUILayout.BeginArea(new Rect(20f, 20f, width, Screen.height - 40f), GUI.skin.box);
        GUILayout.Label("Ghost Animation Preview");
        GUILayout.Label("1 / 2 / 3: animation   Space: replay");

        if (clips == null || clips.Length == 0)
        {
            GUILayout.Label("AnimationClip was not found.");
        }
        else
        {
            for (int i = 0; i < clips.Length; i++)
            {
                string marker = i == currentIndex ? "> " : "  ";
                if (GUILayout.Button($"{marker}{i + 1}: {clips[i].name}"))
                    Play(i);
            }
        }

        GUILayout.EndArea();
    }

    private void Play(int index)
    {
        if (clips == null || index < 0 || index >= clips.Length || clips[index] == null)
            return;

        if (playable.IsValid())
            playable.Destroy();

        playable = AnimationClipPlayable.Create(graph, clips[index]);
        playable.SetApplyFootIK(false);
        playable.SetApplyPlayableIK(false);
        playable.SetTime(0d);
        playable.SetDuration(clips[index].length);
        playable.SetSpeed(1d);

        AnimationPlayableOutput output = (AnimationPlayableOutput)graph.GetOutput(0);
        output.SetSourcePlayable(playable);
        currentIndex = index;

        if (!graph.IsPlaying())
            graph.Play();
    }

    private void OnDestroy()
    {
        if (graph.IsValid())
            graph.Destroy();
    }
}
