using System.Collections;
using TMPro;
using UnityEngine;
using UnityEngine.UI;

/// <summary>
/// Klimasteuerung, Station 2 - Klima-Pult.
/// Im Test-Beet steht eine zufaellige Pflanze. Ihre Werte stehen auf dem Schild im Raum (PuzzleClue).
/// Temperatur, Feuchtigkeit und Licht mit Reglern einstellen und APPLY druecken.
/// Kniff: Licht heizt (+2 Grad pro Stufe) und trocknet (-5 % pro Stufe).
/// </summary>
public class ClimateStation : PuzzleStation
{
    // Reihenfolge: 0 = Orchid, 1 = Cactus, 2 = Fern, 3 = Rose
    private static readonly string[] PlantNames = { "ORCHID", "CACTUS", "FERN", "ROSE" };
    private static readonly int[] NeedTemp = { 24, 34, 18, 22 };
    private static readonly int[] NeedHumidity = { 80, 20, 90, 60 };
    private static readonly int[] NeedLight = { 3, 5, 1, 4 };

    private static readonly string[] RowNames = { "TEMPERATURE", "HUMIDITY", "LIGHT" };
    private static readonly int[] Min = { 10, 0, 0 };
    private static readonly int[] Max = { 40, 100, 5 };
    private static readonly int[] Step = { 1, 5, 1 };
    private static readonly Color[] RowColors =
    {
        new Color32(240, 150, 74, 255), new Color32(92, 192, 240, 255), new Color32(242, 220, 80, 255)
    };

    private const float BarX = -250f;
    private const float BarWidth = 440f;

    [Header("Klima-Pult")]
    [Tooltip("SpriteRenderer der Pflanze im Test-Beet")]
    [SerializeField] private SpriteRenderer testPlantRenderer;
    [Tooltip("Reihenfolge: Orchidee, Kaktus, Farn, Rose")]
    [SerializeField] private Sprite[] plantSprites = new Sprite[4];
    [Tooltip("Sporen-Wolken bei falschen Werten")]
    [SerializeField] private PuzzleAlarm alarm;

    private int plant;
    private readonly int[] value = { 20, 50, 0 };
    private readonly RectTransform[] rows = new RectTransform[3];
    private readonly Image[] fills = new Image[3];
    private readonly RectTransform[] knobs = new RectTransform[3];
    private readonly TMP_Text[] setTexts = new TMP_Text[3];
    private readonly TMP_Text[] measured = new TMP_Text[3];
    private RectTransform applyRect;
    private int dragging = -1;
    private bool busy;

    private int MeasuredTemp => value[0] + 2 * value[2];
    private int MeasuredHumidity => Mathf.Max(0, value[1] - 5 * value[2]);

    private void Reset()
    {
        stationTitle = "CLIMATE CONTROL // TEST BED";
        promptText = "Press F to set the climate";
        frameColor = new Color32(31, 143, 132, 255);
        titleColor = new Color32(110, 220, 200, 255);
    }

    protected override void Awake()
    {
        base.Awake();
        plant = Random.Range(0, PlantNames.Length);

        if (testPlantRenderer != null && plantSprites != null && plant < plantSprites.Length && plantSprites[plant] != null)
            testPlantRenderer.sprite = plantSprites[plant];
    }

    /// <summary>Text fuer die Schilder: 0 = Orchidee, 1 = Kaktus, 2 = Farn, 3 = Rose.</summary>
    public override string GetClue(int index)
    {
        if (index < 0 || index >= PlantNames.Length) return "";
        return "TEMP " + NeedTemp[index] + " C\nHUM " + NeedHumidity[index] + " %\nLIGHT " + NeedLight[index];
    }

    protected override void OnOpen()
    {
        busy = false;
        dragging = -1;

        for (int i = 0; i < 3; i++)
        {
            float y = 190f - i * 140f;
            NewText("Name", content, RowNames[i], 28, RowColors[i], new Vector2(300, 40), new Vector2(BarX - 70, y + 44), TextAlignmentOptions.Left);
            setTexts[i] = NewText("Set", content, "", 26, ColMuted, new Vector2(200, 40), new Vector2(BarX + 120, y + 44), TextAlignmentOptions.Right);
            rows[i] = NewRect("Row", content, new Vector2(BarWidth + 40, 64), new Vector2(BarX, y));
            NewImage("Bar", content, ColPanelDark, new Vector2(BarWidth, 20), new Vector2(BarX, y));
            fills[i] = NewImage("Fill", content, RowColors[i], new Vector2(0, 20), new Vector2(BarX, y));
            knobs[i] = NewImage("Knob", content, ColText, new Vector2(22, 48), new Vector2(BarX, y)).rectTransform;
            measured[i] = NewText("Measured", content, "", 34, ColText, new Vector2(120, 50), new Vector2(BarX + BarWidth / 2f + 66, y));
        }

        Image apply = NewImage("Apply", content, ColGreen, new Vector2(220, 66), new Vector2(BarX, -225));
        NewText("ApplyText", apply.transform, "APPLY", 34, ColPanelDark, new Vector2(220, 66), Vector2.zero);
        applyRect = apply.rectTransform;

        AddInfoPanel("TEST BED",
            "\n\n\n\n\n\nGive this plant exactly what it needs.\n" +
            "Its sign is somewhere in this room.\n\n" +
            "The big numbers are the REAL values in the bed.\n\n" +
            "Careful: light heats up the bed and dries it out.", frameColor);

        if (plantSprites != null && plant < plantSprites.Length && plantSprites[plant] != null)
        {
            Image pic = NewImage("Plant", content, Color.white, new Vector2(140, 150), new Vector2(315, 125));
            pic.sprite = plantSprites[plant];
            pic.preserveAspect = true;
        }

        RefreshRows();
        SetStatus("Drag the sliders. Mouse wheel = small steps.", ColMuted);
    }

    protected override void UpdatePuzzle()
    {
        if (busy) return;

        if (Input.GetMouseButtonDown(0))
        {
            if (MouseOver(applyRect))
            {
                StartCoroutine(Apply());
                return;
            }
            for (int i = 0; i < 3; i++)
                if (MouseOver(rows[i])) dragging = i;
        }

        if (!Input.GetMouseButton(0)) dragging = -1;

        if (dragging >= 0)
        {
            float t = Mathf.InverseLerp(BarX - BarWidth / 2f, BarX + BarWidth / 2f, MouseInContent().x);
            float raw = Mathf.Lerp(Min[dragging], Max[dragging], t);
            SetValue(dragging, Mathf.RoundToInt(raw / Step[dragging]) * Step[dragging]);
            return;
        }

        float wheel = Input.mouseScrollDelta.y;
        if (Mathf.Abs(wheel) < 0.01f) return;
        for (int i = 0; i < 3; i++)
            if (MouseOver(rows[i])) SetValue(i, value[i] + (wheel > 0f ? Step[i] : -Step[i]));
    }

    private void SetValue(int i, int v)
    {
        v = Mathf.Clamp(v, Min[i], Max[i]);
        if (v == value[i]) return;
        value[i] = v;
        Play(clickClip);
        RefreshRows();
    }

    private void RefreshRows()
    {
        for (int i = 0; i < 3; i++)
        {
            float w = BarWidth * Mathf.InverseLerp(Min[i], Max[i], value[i]);
            float left = BarX - BarWidth / 2f;
            float y = knobs[i].anchoredPosition.y;
            fills[i].rectTransform.sizeDelta = new Vector2(w, 20);
            fills[i].rectTransform.anchoredPosition = new Vector2(left + w / 2f, y);
            knobs[i].anchoredPosition = new Vector2(left + w, y);
            setTexts[i].text = "SET " + value[i];
        }

        measured[0].text = MeasuredTemp + " C";
        measured[1].text = MeasuredHumidity + " %";
        measured[2].text = value[2].ToString();
    }

    private IEnumerator Apply()
    {
        busy = true;

        if (MeasuredTemp == NeedTemp[plant] && MeasuredHumidity == NeedHumidity[plant] && value[2] == NeedLight[plant])
        {
            Solve();
            yield break;
        }

        Play(errorClip);
        FlashBackdrop(ColRed);
        SetStatus("WRONG CLIMATE - SPORES RELEASED!", ColRed);
        yield return new WaitForSecondsRealtime(1.2f);

        if (alarm != null) alarm.Trigger();   // erst jetzt, damit man die Wolken auch sieht
        Close();
    }
}