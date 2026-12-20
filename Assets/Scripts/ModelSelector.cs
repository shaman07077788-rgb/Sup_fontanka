using UnityEngine;
using UnityEngine.UI;

public class ModelSelector : MonoBehaviour
{
    public GameObject[] models;
    public Button[] buttons;

    private int selectedCharacterIndex;

    public int SelectedCharacterIndex
    {
        get { return selectedCharacterIndex; }
    }

    private void Start()
    {
        UpdateCharacterDisplay();

        if (buttons == null) return;
        for (int i = 0; i < buttons.Length; i++)
        {
            if (buttons[i] == null) continue;
            int index = i;
            buttons[i].onClick.AddListener(delegate { SelectCharacter(index); });
        }
    }

    public void SelectCharacter(int index)
    {
        if (models == null || models.Length == 0) return;
        selectedCharacterIndex = Mathf.Clamp(index, 0, models.Length - 1);
        UpdateCharacterDisplay();
    }

    private void UpdateCharacterDisplay()
    {
        if (models == null || models.Length == 0) return;
        selectedCharacterIndex = Mathf.Clamp(selectedCharacterIndex, 0, models.Length - 1);

        for (int i = 0; i < models.Length; i++)
        {
            if (models[i] != null)
                models[i].SetActive(i == selectedCharacterIndex);
        }
    }
}
