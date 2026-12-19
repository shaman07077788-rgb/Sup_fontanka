using System.Collections;
using System.Collections.Generic;
using System.Linq;
using TMPro;
using UnityEngine;
using UnityEngine.Jobs;
using UnityEngine.UI;

public class LeaderBoardPanel : MonoBehaviour
{
    [SerializeField] private float templateHeight = 50f; // Âûñîòà ñòðîêè
    //[SerializeField] private int leadersCount = 20; // Êîëè÷åñòâî çàïèñåé

    
    [SerializeField] private Transform _content; // Ðîäèòåëüñêèé îáúåêò
    [SerializeField] private Transform _row; // Äî÷åðíèé îáúåêò

    //private List<HighScoreEntry> _highScoreEntryList;
    private List<Transform> _highScoreEntryTransformList; // Çàïèñè òàáëèöû
    private int _countOfChilds;


    private void Awake()
    {
        //_content = transform.Find("Viewport");
        //_row = _content.Find("Content");

        _countOfChilds = _content.childCount;
        _row.gameObject.SetActive(false);

        //PlayerPrefs.DeleteKey("highScoreTable");

        if (!PlayerPrefs.HasKey("highScoreTable"))
        {
            HighScoreEntry emptyField = new HighScoreEntry();
            string json = JsonUtility.ToJson(emptyField);
            PlayerPrefs.SetString("highScoreTable", json);
            PlayerPrefs.Save();
            Debug.Log("Çàïèñü äîáàâëåíà");
        }

        //GetHighscore();
    }

    public void GetHighscore()
    {
        // Âûãðóæàåì äàííûå
        string jsonString = PlayerPrefs.GetString("highScoreTable");
        Highscores highscores = JsonUtility.FromJson<Highscores>(jsonString);

        // Óäàëÿåì ñîçäàííûå ñòðîêè, ÷òîáû íå äóáëèðîâàëîñü
        while (_content.childCount > _countOfChilds)
        {
            Transform child = _content.Find("Row(Clone)");
            //Debug.Log($"Îáúåêò {child.name} óäàëåí");
            DestroyImmediate(child.gameObject);
        }

        // Ñîðòèðîâêà
        IEnumerable<HighScoreEntry> orderedScoreList;
        orderedScoreList = highscores.highscoreEntryList.OrderByDescending(x => x.score).ThenBy(x => x.time);

        // Çàïîëíÿåì òàáëèöó
        _highScoreEntryTransformList = new List<Transform>();
        foreach (HighScoreEntry highScoreEntry in orderedScoreList)
            CreateHighScoreEntryTransform(highScoreEntry, _content, _highScoreEntryTransformList);
    }

    // Îòðèñîâêà è çàïîëíåíèå ñòðîêè òàáëèöû
    private void CreateHighScoreEntryTransform(HighScoreEntry highScore, Transform container, List<Transform> transformList)
    {
        // Ðèñóåì òàáëèöó
        Transform entryTransform = Instantiate(_row, container);
        RectTransform entryRectTransform = entryTransform.GetComponent<RectTransform>();
        entryRectTransform.anchoredPosition = new Vector2(0, -templateHeight * transformList.Count);
        entryTransform.gameObject.SetActive(true);

        // Çàïîëíÿåì ïîëÿ
        string rank = (transformList.Count + 1).ToString();
        entryTransform.Find("posText").GetComponent<TMP_Text>().text = rank;

        string name = highScore.name;
        entryTransform.Find("nameText").GetComponent<TMP_Text>().text = name;

        int score = highScore.score;
        entryTransform.Find("scoreText").GetComponent<TMP_Text>().text = score.ToString();

        float time = highScore.time;
        entryTransform.Find("timeText").GetComponent<TMP_Text>().text = time.ToString();

        transformList.Add(entryTransform);
    }

    // Äîáàâëåíèå ðåêîðäà
    public void AddHighscoreEntry(string name, int score, float time)
    {
        //Ñîçäàåì îáúåêò
        HighScoreEntry highscoreEntry = new() { name = name, score = score, time = time };

        // Çàãðóæàåì ñîõðàíåííûå äàííûå
        string jsonString = PlayerPrefs.GetString("highScoreTable");
        Highscores highscores = JsonUtility.FromJson<Highscores>(jsonString);

        // Äîáàâëÿåì â ñïèñîê
        highscores.highscoreEntryList.Add(highscoreEntry);

        // Ñîõðàíÿåì â PlayerPrefs
        string json = JsonUtility.ToJson(highscores);
        PlayerPrefs.SetString("highScoreTable", json);
        PlayerPrefs.Save();

        //GetHighscore();

        Debug.Log("Çàïèñàíî " + name + ' ' + score + ' ' +time);
    }

    // Ñïèñîê ðåêîðäîâ
    private class Highscores
    {
        public List<HighScoreEntry> highscoreEntryList;
    }

    // Êëàññ äëÿ ðåêîðäà
    [System.Serializable]
    private class HighScoreEntry
    {
        public int score;
        public string name;
        public float time;
    }
}
