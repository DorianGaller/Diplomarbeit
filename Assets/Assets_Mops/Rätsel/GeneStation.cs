using System.Collections;
using System.Collections.Generic;
using TMPro;
using UnityEngine;
using UnityEngine.UI;

/// <summary>
/// Klimasteuerung, Station 3 - Gen-Sequenzer.
/// Zu 8 Basen den Gegenstrang bauen (Tasten A, T, C, G oder Klick auf die Knoepfe).
/// Regeln stehen nur auf der DNA-Tafel im Raum (PuzzleClue):
/// A-T, C-G. Pinke Basen (mit Stern) sind mutiert, dort kommt derselbe Buchstabe hin.
/// Bei einem Fehler werden die letzten 3 richtigen Basen neu gewuerfelt und der Alarm geht los.
/// </summary>
public class GeneStation : PuzzleStation
{
    private const string Letters = "ATCG";
    private const string Partner = "TAGC";
    private const int Length = 8;
    private const float CellStep = 72f;
    private const float FirstX = -467f;

    private static readonly KeyCode[] Keys = { KeyCode.A, KeyCode.T, KeyCode.C, KeyCode.G };
    private static readonly Color[] LetterColors =
    {
        new Color32(100, 200, 120, 255), new Color32(242, 200, 84, 255),
        new Color32(92, 192, 240, 255), new Color32(240, 138, 80, 255)
    };

    [Header("Gen-Sequenzer")]
    [Tooltip("Drohnen bei einer falschen Sequenz")]
    [SerializeField] private PuzzleAlarm alarm;

    private readonly int[] strand = new int[Length];
    private readonly bool[] mutated = new bool[Length];
    private readonly List<int> answer = new List<int>();

    private readonly Image[] topCells = new Image[Length];
    private readonly Image[] answerCells = new Image[Length];
    private readonly TMP_Text[] topTexts = new TMP_Text[Length];
    private readonly TMP_Text[] answerTexts = new TMP_Text[Length];
    private readonly RectTransform[] letterButtons = new RectTransform[4];
    private RectTransform deleteRect, checkRect;
    private bool busy;

    private void Reset()
    {
        stationTitle = "GENE LAB // SEQUENCER";
        promptText = "Press F to use the sequencer";
        frameColor = new Color32(138, 63, 124, 255);
        titleColor = new Color32(255, 110, 200, 255);
    }

    protected override void Awake()
    {
        base.Awake();

        for (int i = 0; i < Length; i++) strand[i] = Random.Range(0, 4);

        int count = Random.Range(2, 4);   // 2 oder 3 mutierte Basen
        while (count > 0)
        {
            int i = Random.Range(0, Length);
            if (mutated[i]) continue;
            mutated[i] = true;
            count--;
        }
    }

    /// <summary>Text fuer die DNA-Tafel (Index egal).</summary>
    public override string GetClue(int index) =>
        "A pairs with T\nC pairs with G\n\n<color=#D0409A>PINK * = MUTATED</color>\nUse the same\nletter again";

    protected override void OnOpen()
    {
        busy = false;

        NewText("StrandTitle", content, "STRAND", 26, ColMuted, new Vector2(560, 40), new Vector2(-215, 215), TextAlignmentOptions.Left);
        NewText("AnswerTitle", content, "YOUR COUNTERPART", 26, ColMuted, new Vector2(560, 40), new Vector2(-215, 15), TextAlignmentOptions.Left);

        for (int i = 0; i < Length; i++)
        {
            float x = FirstX + i * CellStep;
            NewImage("Bond", content, ColLine, new Vector2(6, 110), new Vector2(x, 60));
            topCells[i] = NewImage("Base", content, ColPanelDark, new Vector2(64, 84), new Vector2(x, 145));
            topTexts[i] = NewText("Letter", content, "", 42, ColText, new Vector2(64, 84), new Vector2(x, 145));
            answerCells[i] = NewImage("Slot", content, ColPanelDark, new Vector2(64, 84), new Vector2(x, -55));
            answerTexts[i] = NewText("Letter", content, "", 42, ColText, new Vector2(64, 84), new Vector2(x, -55));
        }

        for (int k = 0; k < 4; k++)
        {
            Image b = NewImage("Button " + Letters[k], content, LetterColors[k], new Vector2(84, 72), new Vector2(-461 + k * 98, -190));
            NewText("Letter", b.transform, Letters[k].ToString(), 40, ColPanelDark, new Vector2(84, 72), Vector2.zero);
            letterButtons[k] = b.rectTransform;
        }

        deleteRect = NewButton("DEL", ColLine, ColText, new Vector2(-73, -190), 76);
        checkRect = NewButton("CHECK", ColGreen, ColPanelDark, new Vector2(34, -190), 122);

        AddInfoPanel("SEQUENCER",
            "Build the matching strand.\n\n" +
            "Keys: A  T  C  G\n" +
            "Backspace: delete\n" +
            "Enter: check\n\n" +
            "The pairing rules are on the DNA board in this room.\n\n" +
            "<color=#FF6EC8>Some bases are mutated.</color>\n\n" +
            "A wrong strand wakes up the drones.", frameColor);

        Refresh();
        SetStatus("Fill all 8 slots, then CHECK.", ColMuted);
    }

    private RectTransform NewButton(string label, Color back, Color textColor, Vector2 pos, float width)
    {
        Image b = NewImage(label, content, back, new Vector2(width, 72), pos);
        NewText("Text", b.transform, label, 28, textColor, new Vector2(width, 72), Vector2.zero);
        return b.rectTransform;
    }

    protected override void UpdatePuzzle()
    {
        if (busy) return;
        bool click = Input.GetMouseButtonDown(0);

        for (int k = 0; k < 4; k++)
            if (Input.GetKeyDown(Keys[k]) || (click && MouseOver(letterButtons[k])))
            {
                Add(k);
                return;
            }

        if (Input.GetKeyDown(KeyCode.Backspace) || (click && MouseOver(deleteRect)))
        {
            if (answer.Count == 0) return;
            answer.RemoveAt(answer.Count - 1);
            Play(clickClip);
            Refresh();
        }
        else if (Input.GetKeyDown(KeyCode.Return) || (click && MouseOver(checkRect)))
        {
            if (answer.Count < Length)
            {
                Play(errorClip);
                SetStatus("The strand is not complete.", ColYellow);
                return;
            }
            StartCoroutine(Check());
        }
    }

    private void Add(int letter)
    {
        if (answer.Count >= Length) return;
        answer.Add(letter);
        Play(clickClip);
        Refresh();
    }

    private int Correct(int i) => mutated[i] ? strand[i] : Letters.IndexOf(Partner[strand[i]]);

    private IEnumerator Check()
    {
        busy = true;

        int wrong = -1;
        for (int i = 0; i < Length && wrong < 0; i++)
            if (answer[i] != Correct(i)) wrong = i;

        if (wrong < 0)
        {
            Solve();
            yield break;
        }

        answerCells[wrong].color = ColRed;
        Play(errorClip);
        FlashBackdrop(ColRed);
        SetStatus("SEQUENCE REJECTED - DRONES INCOMING!", ColRed);
        yield return new WaitForSecondsRealtime(1.4f);

        // Alles ab dem Fehler ist weg, dazu werden bis zu 3 richtige Basen davor neu gewuerfelt
        int keep = Mathf.Max(0, wrong - 3);
        for (int i = keep; i <= wrong; i++) strand[i] = (strand[i] + Random.Range(1, 4)) % 4;
        answer.RemoveRange(keep, answer.Count - keep);

        if (alarm != null) alarm.Trigger();
        Close();
    }

    private void Refresh()
    {
        for (int i = 0; i < Length; i++)
        {
            topCells[i].color = mutated[i] ? titleColor : ColPanelDark;
            topTexts[i].text = Letters[strand[i]] + (mutated[i] ? "*" : "");
            topTexts[i].color = mutated[i] ? ColPanelDark : LetterColors[strand[i]];

            bool filled = i < answer.Count;
            answerTexts[i].text = filled ? Letters[answer[i]].ToString() : i == answer.Count ? "_" : "";
            answerTexts[i].color = filled ? LetterColors[answer[i]] : ColMuted;
            answerCells[i].color = ColPanelDark;
        }
    }
}