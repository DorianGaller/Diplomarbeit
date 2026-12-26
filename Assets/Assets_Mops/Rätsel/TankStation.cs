using System.Collections;
using TMPro;
using UnityEngine;
using UnityEngine.UI;

/// <summary>
/// Klimasteuerung, Station 1 - Wassertanks.
/// Drei Tanks (8, 5 und 3 Liter). Erst den vollen, dann den Ziel-Tank anklicken:
/// Das Wasser fliesst, bis der eine leer oder der andere voll ist.
/// Ziel: genau 4 Liter in Tank B. Kuerzeste Loesung: 6 Zuege.
/// </summary>
public class TankStation : PuzzleStation
{
    private static readonly int[] Capacity = { 8, 5, 3 };
    private static readonly string[] Names = { "A", "B", "C" };
    private const int GoalTank = 1;
    private const int GoalLiters = 4;

    private const float LiterHeight = 42f;
    private const float TankWidth = 150f;
    private const float Bottom = -190f;

    private static readonly Color ColWater = new Color32(47, 140, 203, 255);
    private static readonly Color ColGlass = new Color32(180, 212, 218, 255);

    private readonly int[] liters = new int[3];
    private readonly RectTransform[] tankRects = new RectTransform[3];
    private readonly Image[] frames = new Image[3];
    private readonly Image[] water = new Image[3];
    private readonly TMP_Text[] labels = new TMP_Text[3];
    private RectTransform resetRect;
    private TMP_Text movesText;
    private int selected;
    private int moves;
    private bool busy;

    private void Reset()
    {
        stationTitle = "WATER RESERVE // TANK CONTROL";
        promptText = "Press F to open tank control";
        frameColor = new Color32(31, 143, 132, 255);
        titleColor = new Color32(110, 220, 200, 255);
    }

    protected override void OnOpen()
    {
        for (int i = 0; i < 3; i++)
        {
            float x = -430f + i * 205f;
            float h = Capacity[i] * LiterHeight;
            Vector2 mid = new Vector2(x, Bottom + h / 2f);

            tankRects[i] = NewRect("Tank " + Names[i], content, new Vector2(TankWidth + 24, h + 24), mid);
            frames[i] = NewImage("Frame", content, ColGlass, new Vector2(TankWidth + 16, h + 16), mid);
            NewImage("Glass", content, ColPanelDark, new Vector2(TankWidth, h), mid);
            water[i] = NewImage("Water", content, ColWater, new Vector2(TankWidth, 0), mid);

            for (int k = 1; k < Capacity[i]; k++)
                NewImage("Mark", content, ColMuted, new Vector2(20, 3), new Vector2(x - TankWidth / 2f + 10, Bottom + k * LiterHeight));

            labels[i] = NewText("Label", content, "", 30, ColText, new Vector2(200, 44), new Vector2(x, Bottom - 36));
        }

        float goalY = Bottom + GoalLiters * LiterHeight;
        NewImage("Goal", content, ColYellow, new Vector2(TankWidth + 16, 5), new Vector2(-225f, goalY));
        NewText("GoalText", content, "GOAL " + GoalLiters + " L", 26, ColYellow, new Vector2(180, 36), new Vector2(-225f, Bottom + 5 * LiterHeight + 34));

        movesText = NewText("Moves", content, "", 26, ColMuted, new Vector2(200, 40), new Vector2(-20f, 200));
        Image reset = NewImage("Reset", content, ColLine, new Vector2(170, 56), new Vector2(-20f, 140));
        NewText("ResetText", reset.transform, "RESET", 28, ColText, new Vector2(170, 56), Vector2.zero);
        resetRect = reset.rectTransform;

        AddInfoPanel("TANK MANUAL",
            "Goal: exactly 4 liters in tank B.\n\n" +
            "1. Click a tank with water.\n" +
            "2. Click the tank you want to fill.\n\n" +
            "The pump only stops when one tank is EMPTY or the other one is FULL.\n\n" +
            "There is no measuring cup. Use the small tank to keep track.\n\n" +
            "Stuck? Hit RESET.", frameColor);

        ResetTanks();
    }

    protected override void UpdatePuzzle()
    {
        if (busy || !Input.GetMouseButtonDown(0)) return;

        if (MouseOver(resetRect))
        {
            Play(clickClip);
            ResetTanks();
            return;
        }

        for (int i = 0; i < 3; i++)
        {
            if (!MouseOver(tankRects[i])) continue;
            ClickTank(i);
            return;
        }
    }

    private void ClickTank(int i)
    {
        if (selected == i)
        {
            Select(-1);
            return;
        }

        if (selected < 0)
        {
            if (liters[i] == 0)
            {
                Play(errorClip);
                SetStatus("Tank " + Names[i] + " is empty.", ColRed);
                return;
            }
            Select(i);
            SetStatus("Tank " + Names[i] + " selected. Where should the water go?", ColMuted);
            return;
        }

        int amount = Mathf.Min(liters[selected], Capacity[i] - liters[i]);
        if (amount == 0)
        {
            Play(errorClip);
            SetStatus("Tank " + Names[i] + " is already full.", ColRed);
            return;
        }

        StartCoroutine(Pour(selected, i, amount));
    }

    private IEnumerator Pour(int from, int to, int amount)
    {
        busy = true;
        Play(clickClip);

        int fromStart = liters[from], toStart = liters[to];
        for (float t = 0f; t < 1f; t += Time.unscaledDeltaTime / 0.6f)
        {
            float moved = amount * Mathf.SmoothStep(0f, 1f, t);
            SetLevel(from, fromStart - moved);
            SetLevel(to, toStart + moved);
            yield return null;
        }

        liters[from] -= amount;
        liters[to] += amount;
        moves++;
        Select(-1);
        RefreshAll();
        busy = false;

        if (liters[GoalTank] == GoalLiters)
            Solve();
        else
            SetStatus("Click a tank with water.", ColMuted);
    }

    private void ResetTanks()
    {
        busy = false;
        moves = 0;
        for (int i = 0; i < 3; i++) liters[i] = i == 0 ? Capacity[0] : 0;
        Select(-1);
        RefreshAll();
        SetStatus("Click a tank with water.", ColMuted);
    }

    private void Select(int i)
    {
        selected = i;
        for (int k = 0; k < 3; k++) frames[k].color = k == i ? ColYellow : ColGlass;
    }

    private void RefreshAll()
    {
        for (int i = 0; i < 3; i++)
        {
            SetLevel(i, liters[i]);
            labels[i].text = Names[i] + ":  " + liters[i] + " / " + Capacity[i] + " L";
        }
        movesText.text = "MOVES: " + moves;
    }

    private void SetLevel(int i, float amount)
    {
        float h = amount * LiterHeight;
        RectTransform rt = water[i].rectTransform;
        rt.sizeDelta = new Vector2(TankWidth, h);
        rt.anchoredPosition = new Vector2(rt.anchoredPosition.x, Bottom + h / 2f);
    }
}