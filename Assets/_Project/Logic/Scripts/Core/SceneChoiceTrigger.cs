using System;
using System.Collections.Generic;
using UnityEngine;

[Serializable]
public struct SceneDestination
{
    public string buttonLabel;
    public string targetSceneName;
}

public enum ChoicePositionMode
{
    CanvasAnchoredPosition,
    WorldToCanvasOffset
}

[RequireComponent(typeof(Collider2D))]
public class SceneChoiceTrigger : MonoBehaviour
{
    [Header("Player Detection")]
    [SerializeField] private string playerTag = "Player";

    [Header("Posisi Tombol Kustom")]
    [SerializeField] private ChoicePositionMode positionMode = ChoicePositionMode.CanvasAnchoredPosition;
    [SerializeField] private Vector2 customPositionOrOffset = new Vector2(200f, -100f);

    [Header("Pilihan Scene Tujuan")]
    [SerializeField] private List<SceneDestination> destinations = new List<SceneDestination>();

    [Header("Debug")]
    [SerializeField] private bool showDebugLogs = true;

    private bool playerInside;

    private void Reset()
    {
        Collider2D col = GetComponent<Collider2D>();
        col.isTrigger = true;
    }

    private void OnTriggerEnter2D(Collider2D other)
    {
        if (!other.CompareTag(playerTag)) return;

        playerInside = true;

        if (showDebugLogs)
        {
            Debug.Log($"[SceneChoiceTrigger] '{other.name}' masuk ke '{gameObject.name}'. Total tujuan: {destinations.Count}");
        }

        if (destinations.Count == 0)
        {
            if (showDebugLogs)
            {
                Debug.LogWarning($"[SceneChoiceTrigger] Destinations di '{gameObject.name}' masih kosong!");
            }
            return;
        }

        if (SceneChoiceUI.Instance != null)
        {
            SceneChoiceUI.Instance.ShowChoices(destinations, positionMode, customPositionOrOffset, transform.position);
        }
        else if (showDebugLogs)
        {
            Debug.LogWarning("[SceneChoiceTrigger] SceneChoiceUI.Instance bernilai null! Pastikan SceneChoiceUI sudah terpasang pada GameObject aktif di scene.");
        }
    }

    private void OnTriggerExit2D(Collider2D other)
    {
        if (!other.CompareTag(playerTag)) return;

        playerInside = false;

        if (showDebugLogs)
        {
            Debug.Log($"[SceneChoiceTrigger] '{other.name}' keluar dari '{gameObject.name}'.");
        }

        if (SceneChoiceUI.Instance != null)
        {
            SceneChoiceUI.Instance.HideChoices();
        }
    }

    private void OnDisable()
    {
        if (playerInside && SceneChoiceUI.Instance != null)
        {
            SceneChoiceUI.Instance.HideChoices();
        }
        playerInside = false;
    }
}