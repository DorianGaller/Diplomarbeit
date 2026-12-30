using System.Collections;
using System.Collections.Generic;
using TMPro;
using UnityEngine;
using UnityEngine.UI;

// Gehört auf den Canvas (immer aktiv), NICHT auf das Panel, das ausgeblendet wird.
public class AchievementPopup : MonoBehaviour
{
    public AchievementManager manager;
    public GameObject panel;
    public Image icon;
    public TMP_Text title;
    public float duration = 3f;

    readonly Queue<AchievementDefinition> queue = new Queue<AchievementDefinition>();
    bool showing;

    void Start()
    {
        panel.SetActive(false);
        manager.Unlocked += Enqueue;
    }

    void OnDestroy()
    {
        if (manager != null) manager.Unlocked -= Enqueue;
    }

    void Enqueue(AchievementDefinition a)
    {
        queue.Enqueue(a);
        if (!showing) StartCoroutine(ShowAll());
    }

    IEnumerator ShowAll()
    {
        showing = true;
        while (queue.Count > 0)
        {
            var a = queue.Dequeue();
            icon.sprite = a.icon;
            title.text = a.title;
            panel.SetActive(true);
            yield return new WaitForSecondsRealtime(duration); // läuft auch bei Pause
            panel.SetActive(false);
            yield return new WaitForSecondsRealtime(0.3f);
        }
        showing = false;
    }
}
