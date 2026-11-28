using UnityEngine;

[CreateAssetMenu(fileName = "DummySettings", menuName = "Game/Dummy Settings")]
public class DummySettings : ScriptableObject
{
    public GameObject[] dummyPrefabs;
    public Sprite[] clothingPool;
    public string[] nameParts;              // части для генерации имени

    [Header("Коэффициент торговли (рандом)")]
    public float minCoefficient = 1.0f;
    public float maxCoefficient = 1.5f;

    [Header("Диалоги для пустышек")]
    public TextAsset[] dialogueFiles;
}