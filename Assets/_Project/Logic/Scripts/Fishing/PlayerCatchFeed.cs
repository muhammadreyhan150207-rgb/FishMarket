using System.Collections;
using UnityEngine;
using UnityEngine.UI;
using TMPro; // Hapus jika memakai UI Text biasa

public class PlayerCatchFeed : MonoBehaviour
{
    [Header("Referensi World UI")]
    public RectTransform popupGroup; // Wadah isi icon + nama ikan
    public Image imgFishIcon;
    public TMP_Text txtFishName;   // Ganti ke 'Text' jika tidak pakai TMP

    [Header("Pengaturan Gerak (Anchored / Local Space)")]
    [Tooltip("Posisi awal di atas karakter (X = 0 agar selalu di tengah kepala)")]
    public Vector2 posisiMuncul = new Vector2(0f, 10f);
    [Tooltip("Posisi akhir turun ke arah badan karakter (X = 0 agar lurus ke bawah)")]
    public Vector2 posisiMasuk = new Vector2(0f, -150f);
    public float durasiMuncul = 0.25f;
    public float durasiTahan = 1f;
    public float durasiTurun = 0.35f;

    [Header("Audio")]
    public bool playCatchSfx = true;

    private Coroutine animRoutine;
    private Vector3 initialScale = Vector3.one;

    private void Awake()
    {
        if (popupGroup != null)
        {
            if (popupGroup.localScale.sqrMagnitude > 0.0001f)
            {
                initialScale = new Vector3(
                    Mathf.Abs(popupGroup.localScale.x),
                    Mathf.Abs(popupGroup.localScale.y),
                    popupGroup.localScale.z
                );
            }

            popupGroup.gameObject.SetActive(false);
        }
    }

    private void LateUpdate()
    {
        Vector3 anchorPos = transform.localPosition;
        if (!Mathf.Approximately(anchorPos.x, 0f))
        {
            anchorPos.x = 0f;
            transform.localPosition = anchorPos;
        }

        ForcePositiveWorldScaleX(transform);

        if (popupGroup != null && popupGroup.gameObject.activeSelf)
        {
            Vector2 anchored = popupGroup.anchoredPosition;
            if (!Mathf.Approximately(anchored.x, 0f))
            {
                anchored.x = 0f;
                popupGroup.anchoredPosition = anchored;
            }

            ForcePositiveWorldScaleX(popupGroup);
        }

        if (txtFishName != null)
        {
            ForcePositiveWorldScaleX(txtFishName.rectTransform);
        }
    }

    private void ForcePositiveWorldScaleX(Transform target)
    {
        if (target == null) return;

        float parentLossyX = target.parent != null ? target.parent.lossyScale.x : 1f;
        float desiredSign = parentLossyX < 0f ? -1f : 1f;

        Vector3 s = target.localScale;
        float absX = Mathf.Abs(s.x) < 0.0001f ? 1f : Mathf.Abs(s.x);
        float targetX = absX * desiredSign;

        if (!Mathf.Approximately(s.x, targetX))
        {
            s.x = targetX;
            target.localScale = s;
        }
    }

    // Overload kompatibel dengan pemanggilan lama
    public void MainkanEfekTangkapan(string namaIkan, Sprite spriteIkan)
    {
        MainkanEfekTangkapan(namaIkan, spriteIkan, FishRarity.Common);
    }

    // Panggil fungsi ini tepat setelah ikan masuk ke inventory/penyimpanan
    public void MainkanEfekTangkapan(string namaIkan, Sprite spriteIkan, FishRarity rarity)
    {
        if (!gameObject.activeInHierarchy)
        {
            gameObject.SetActive(true);
        }

        if (txtFishName != null)
            txtFishName.text = namaIkan;

        if (imgFishIcon != null)
        {
            imgFishIcon.sprite = spriteIkan;
            imgFishIcon.gameObject.SetActive(spriteIkan != null);
        }

        if (playCatchSfx && FishingAudioManager.Instance != null)
        {
            FishingAudioManager.Instance.PlayCatchFishSFX(rarity);
        }

        if (animRoutine != null)
        {
            StopCoroutine(animRoutine);
            animRoutine = null;
        }

        if (popupGroup != null)
        {
            animRoutine = StartCoroutine(AnimasiMasukInventory());
        }
    }

    private IEnumerator AnimasiMasukInventory()
    {
        if (popupGroup == null) yield break;

        popupGroup.gameObject.SetActive(true);
        popupGroup.anchoredPosition = new Vector2(0f, posisiMuncul.y);
        popupGroup.localScale = Vector3.zero;

        float t = 0f;
        while (t < durasiMuncul)
        {
            t += Time.deltaTime;
            float p = Mathf.Clamp01(t / durasiMuncul);
            float easeOut = Mathf.Sin(p * Mathf.PI * 0.5f);
            popupGroup.localScale = initialScale * easeOut;
            yield return null;
        }
        popupGroup.localScale = initialScale;

        yield return new WaitForSeconds(durasiTahan);

        t = 0f;
        while (t < durasiTurun)
        {
            t += Time.deltaTime;
            float p = Mathf.Clamp01(t / durasiTurun);
            float easeIn = p * p;

            float currentY = Mathf.Lerp(posisiMuncul.y, posisiMasuk.y, easeIn);
            popupGroup.anchoredPosition = new Vector2(0f, currentY);

            float scaleFactor = Mathf.Lerp(1f, 0.1f, easeIn);
            popupGroup.localScale = initialScale * scaleFactor;
            yield return null;
        }

        popupGroup.anchoredPosition = new Vector2(0f, posisiMasuk.y);
        popupGroup.gameObject.SetActive(false);
        animRoutine = null;
    }
}
