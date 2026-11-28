using UnityEngine;
using System.Collections.Generic;

public enum InspectionZone { Face, Hands, Shoes, Clothes, Items, Mirror }
public enum ClueType { TrueClue, FalseDetail }
public enum DecisionType { ToOwnFloor, ToOtherFloor, KickOut }
public enum ConsequenceType { Announcement, CabinChange, Rumor }
public enum ConsequenceTiming { Immediate, NextShift }

[System.Serializable]
public class DialogueOption
{
    public string optionText;
    [TextArea] public string answerText;
    [Tooltip("Необязательно. Пусто = портрет не меняется.")]
    public Sprite reactionSprite;
}

[System.Serializable]
public class QuestionData
{
    public List<DialogueOption> options = new List<DialogueOption>();
}

[System.Serializable]
public class ClueData
{
    public InspectionZone zone;
    public string zoneName;
    [TextArea] public string thoughtText;
    public ClueType type;
    public int truthValue = 5;
    [Header("Открывает вопрос (пусто = ничего)")]
    public QuestionData linkedQuestion;
}

[System.Serializable]
public class ConsequenceEffect
{
    public ConsequenceType type;
    public ConsequenceTiming timing = ConsequenceTiming.NextShift;
    public Sprite effectSprite;
    [TextArea] public string effectText;
    public bool requiresClick = true;
}

[System.Serializable]
public class ConsequenceData
{
    public bool replacementConfirmed;
    public List<ConsequenceEffect> effects = new List<ConsequenceEffect>();
}

[System.Serializable]
public class PassengerModel
{
    [TextArea] public string greeting;
    public List<ClueData> clues = new List<ClueData>();
    public List<QuestionData> baseQuestions = new List<QuestionData>();
    public List<QuestionData> unlockedQuestions = new List<QuestionData>();
    public ConsequenceData consequence = new ConsequenceData();
}

[System.Serializable]
public class ZoneLayoutEntry
{
    public InspectionZone zone;
    [Tooltip("Левый нижний угол зоны в пикселях холста 1920x1080")]
    public float x;
    public float y;
    public float width;
    public float height;
}

[CreateAssetMenu(fileName = "NewPassenger", menuName = "Namekeeper/Passenger Card")]
public class PassengerCard : ScriptableObject
{
    public string passengerName;
    public int age;
    public int floor;
    public int apartment;
    [TextArea] public string dossierText;
    [Header("Спрайты: настоящий и двойник")]
    public Sprite realSprite;
    public Sprite fakeSprite;
    [Tooltip("Запасной спрайт, если real/fake не заданы")]
    public Sprite sprite;
    public Sprite GetSprite(bool isFake) => isFake ? (fakeSprite != null ? fakeSprite : sprite) : (realSprite != null ? realSprite : sprite);
    [Header("Зоны осмотра для этого NPC (пиксели 1920x1080, пусто = шаблон)")]
    public List<ZoneLayoutEntry> zoneLayout = new List<ZoneLayoutEntry>();
    [Header("Блокер тела NPC — свой для каждого (пиксели 1920x1080)")]
    [Tooltip("Прямоугольник тела именно этого NPC. Если ширина/высота = 0, берётся объединение его зон осмотра без зеркала.")]
    public float blockerX;
    public float blockerY;
    public float blockerWidth;
    public float blockerHeight;
    public bool HasBlockerRect() => blockerWidth > 0f && blockerHeight > 0f;
    public PassengerModel realModel = new PassengerModel();
    public PassengerModel fakeModel = new PassengerModel();
    public PassengerModel GetModel(bool isFake) => isFake ? fakeModel : realModel;
}
