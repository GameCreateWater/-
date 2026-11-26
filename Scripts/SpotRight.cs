using NUnit.Framework;
using System.Collections;
using System.Collections.Generic;
using System.Drawing;
using UnityEngine;

public class SpotRight : MonoBehaviour
{
    [SerializeField] private float coleTime = 10;
    private List<GameObject> spot = new List<GameObject>();

    private void Awake()
    {
        foreach (Transform obj in transform)
        {
            foreach (Transform objs in obj.transform)
            {
                spot.Add(objs.gameObject);
            }
        }
        StartCoroutine(EndSpot());
    }

    private IEnumerator EndSpot()
    {
        while (true)
        {
            foreach (GameObject go in spot)
            {
                go.GetComponent<Renderer>().material.color =
                                    UnityEngine.Color.HSVToRGB(Random.Range(0f, 1f), 1f, 1f);
                if (Random.Range(0, 2) == 0)
                {
                    go.SetActive(!go.activeInHierarchy);
                }
            }
            yield return new WaitForSecondsRealtime(coleTime);
        }
    }
}
