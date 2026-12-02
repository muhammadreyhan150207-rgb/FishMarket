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
    [Tooltip("Posisi awal di atas karakter (Y lebih besar)")]
    public Vector2 posisiMuncul = new Vector2(0f, 60f);
    [Tooltip("Posisi akhir turun ke arah badan karakter (Y lebih kecil / negatif)")]
    public Vector2 posisiMasuk = new Vector2(0f, -120f);
    public float durasiMuncul = 0.25f;
    public float durasiTahan = 0.55f;
    public float durasiTurun = 0.35f;

    private Coroutine animRoutine;
    private Vector3 initialScale = new Vector3(0.15f, 0.15f, 1f);

    private void Awake()
    {
        if (popupGroup != null)
        {
            // Simpan scale awal dari RectTransform (misalnya 0.15, 0.15, 1)
            if (popupGroup.localScale.sqrMagnitude > 0.0001f)
                initialScale = popupGroup.localScale;

            popupGroup.gameObject.SetActive(false);
        }
    }

    // Panggil fungsi ini tepat setelah ikan masuk ke inventory/penyimpanan
    public void MainkanEfekTangkapan(string namaIkan, Sprite spriteIkan)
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
        popupGroup.anchoredPosition = posisiMuncul;
        popupGroup.localScale = Vector3.zero;

        // 1. Muncul cepat di atas kepala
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

        // 2. Tahan sebentar biar nama & bentuk ikannya terbaca
        yield return new WaitForSeconds(durasiTahan);

        // 3. Turun ke arah badan karakter (dari posisiMuncul -> posisiMasuk) sambil mengecil
        t = 0f;
        while (t < durasiTurun)
        {
            t += Time.deltaTime;
            float p = Mathf.Clamp01(t / durasiTurun);
            float easeIn = p * p;

            // Pastikan arahnya selalu dari posisiMuncul (atas) ke posisiMasuk (bawah)
            popupGroup.anchoredPosition = Vector2.Lerp(posisiMuncul, posisiMasuk, easeIn);

            float scaleFactor = Mathf.Lerp(1f, 0.1f, easeIn);
            popupGroup.localScale = initialScale * scaleFactor;
            yield return null;
        }

        popupGroup.anchoredPosition = posisiMasuk;
        popupGroup.gameObject.SetActive(false);
        animRoutine = null;
    }
}