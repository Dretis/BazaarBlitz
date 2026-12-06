using Coffee.UIEffects;
using Core;
using LitMotion;
using LitMotion.Extensions;
using System;
using System.Collections;
using System.Collections.Generic;
using TMPro;
using UnityEngine;
using UnityEngine.UI;

public class PlayerScoreHandler : MonoBehaviour
{
    public enum PlayerEmotion
    {
        Normal,
        Dead,
        Happy,
        Good,
        Evil,
        Devious
    }

    //private EntityPiece assignedPlayer;
    //private EntityData assignedEntity;
    //private PlayerState assignedPlayerState;
    private int assignedPlayerId;
    [SerializeField] private CanvasGroup scoreGroup;
    [Space]
    [SerializeField] private int playerMoneyNumber;
    [SerializeField] private int playerHPNumber;
    [SerializeField] private int playerExpNumber;

    [Header("Colors")]
    [SerializeField] private Color goalMoneyColor;
    [SerializeField] private Color negativeMoneyColor;

    [Space]
    [SerializeField] private Color healthyColor;
    [SerializeField] private Color injuredColor;
    [SerializeField] private Color dangerColor;

    [Space]
    [SerializeField] private Color greenStampColor;
    [SerializeField] private Color redStampColor;
    [SerializeField] private Color blueStampColor;
    [SerializeField] private Color orangeStampColor;

    [Header("Color Gradients")]
    [SerializeField] private List<TMP_ColorGradient> levelColorGradients;
    [SerializeField] private List<TMP_ColorGradient> actionTypeGradients;

    [Header("General UI Elements")]
    [SerializeField] private TextMeshProUGUI playerName;
    //[SerializeField] private TextMeshProUGUI playerLevel;
    //[SerializeField] private TextMeshProUGUI playerExp;

    //[SerializeField] private List<TextMeshProUGUI> playerMoneys;
    //[SerializeField] private List<TypewriterCore> playerMoneys;
    [Space]
    [SerializeField] private TMP_Text playerMoney;
    
    [SerializeField] private TextMeshProUGUI playerCurrentHP;
    [SerializeField] private TextMeshProUGUI playerMaxHP;
    [Space]
    [SerializeField] private TextMeshProUGUI playerLevel;
    [SerializeField] private TextMeshProUGUI playerExp;
    [SerializeField] private TextMeshProUGUI playerNextExp;
    [Space]
    //[SerializeField] private List<Image> playerImages;
    [SerializeField] private SpriteRenderer playerSprite;
    [SerializeField] private List<Sprite> playerEmotions = new();
    [SerializeField] private PlayerPaletteLoader playerPaletteLoader;

    [Header("Stamp Elements")]
    [SerializeField] private Image greenStamp;
    [SerializeField] private Image redStamp;
    [SerializeField] private Image blueStamp;
    [SerializeField] private Image orangeStamp;

    [Header("\"More Info\" UI Elements")]
    [SerializeField] private GameObject playerInfoDiceHolder;
    [SerializeField] private List<TextMeshProUGUI> playerInfoDiceNumber = new List<TextMeshProUGUI>();

    [SerializeField] private GameObject playerInfoInvHolder;
    [SerializeField] private List<Image> playerInfoInvItems = new List<Image>();

    [Header("\"More Info\" UI Talent Elements")]
    [SerializeField] private CanvasGroup unlockTalentGroup;

    [SerializeField] private CanvasGroup moneyInterestGroup;
    [SerializeField] private TextMeshProUGUI moneyInterestText;

    [SerializeField] private CanvasGroup powerGroup;
    [SerializeField] private CanvasGroup speedDiceGroup;
    [SerializeField] private List<TextMeshProUGUI> speedDiceNumber = new List<TextMeshProUGUI>();

    public CanvasGroup UnlockTalentGroup => unlockTalentGroup;
    public CanvasGroup MoneyInterestGroup => moneyInterestGroup;
    public CanvasGroup PowerGroup => powerGroup;
    public CanvasGroup SpeedDiceGroup => speedDiceGroup;

    [Header("Active Effects / Buffs Indicator")]
    [SerializeField] private GameObject effectIndicatorPrefab;
    [SerializeField] private RectTransform activeEffectsGridContainer;

    [Header("UI Effects")]
    [SerializeField] private UIEffect currentPlayerEffect;
    [SerializeField] private UIEffect moneyShineEffect;

    [Header("Broadcast On Event Channels")]
    public PlayerEventChannelSO m_CheerForPlayer;
    
    public void AssignPlayerToScore(PlayerState ps)
    {
        assignedPlayerId = ps.Id;
        //assignedPlayerState = ps;
    }

    public void InitialScoreSetup(GameState state)
    {
        // Set name
        var assignedPlayerState = state.Players[assignedPlayerId];
        //playerName.text = "" + assignedPlayerState.entityName;
        SetPlayerName(assignedPlayerState.EntityData.EntityName);

        // Set Color of Baggie in score
        //playerImage.color = assignedPlayerState.playerColor - new Color32(0, 0, 0, 0); // minus transparency

        //var palette = assignedPlayer.GetComponent<PlayerPaletteLoader>().GetInspectorPalette();
        var palette = assignedPlayerState.CosmeticData.EntityPalette;
        playerPaletteLoader.SetInspectorPalette(palette);

        playerMoneyNumber = assignedPlayerState.EntityData.Money;
        playerHPNumber = assignedPlayerState.EntityData.Health;

        //Debug.Log($"playerInfoDiceNumbers[{i}] = {playerInfoDiceHolder[i]}");
        /*
        playerInfoDiceNumber.Add(null);
        var tempDiceList = new List<TextMeshProUGUI>();

        foreach (Transform child in playerInfoDiceHolder.transform)
        {
            tempDiceList.Add(child.gameObject.GetComponentInChildren<TextMeshProUGUI>());
        }
        playerInfoDiceNumber = tempDiceList;
        */
        //playerInfoInvItems.Add(null);
        //var tempInvList = new List<Image>();
        //foreach (Transform child in playerInfoInvHolder.transform)
        //{
        //    tempInvList.Add(child.GetComponentInChildren<Image>());
        //}
        //playerInfoInvItems = tempInvList;

        UpdateScore(state);

        SetMoney(assignedPlayerState.EntityData.Money);
        playerMoney.GetComponent<UIEffect>().enabled = false;

        //greenStamp.color -= new Color(0, 0, 0, 0.75f);
        //redStamp.color -= new Color(0, 0, 0, 0.75f);
        //blueStamp.color -= new Color(0, 0, 0, 0.75f);
        //orangeStamp.color -= new Color(0, 0, 0, 0.75f);
        //greenStamp.enabled = false;
        //redStamp.enabled = false;
        //blueStamp.enabled = false;
        //orangeStamp.enabled = false;
        unlockTalentGroup.alpha = 1;
        moneyInterestGroup.alpha = 0;
        powerGroup.alpha = 0;
        speedDiceGroup.alpha = 0;
    }

    public void DisablePlayerScore()
    {
        Debug.Log($"DisablePlayerScore() | Disabling/hiding this {name}");
        gameObject.SetActive(false);
        currentPlayerEffect.enabled = false;
        this.enabled = false;
    }

    public void UpdateScore(GameState state)
    {
        // Update specific player score on the scoreboard based on their ID.
        UpdateLevel(state);

        UpdateMoney(state);

        UpdateHealth(state);

        UpdateInfoDiceNumbers(state);

        UpdateInfoInvItems(state);

        UpdateMoneyInterest(state); // maybe only if you have interest

        UpdateHeldStamps(state);
    }

    public void ShowScoreVisual()
    {
        
        LMotion.Create(scoreGroup.alpha, 1, 0.25f)
            .WithEase(Ease.OutQuad)
            .Bind(x => scoreGroup.alpha = x);

        var opaque = playerSprite.color;
        opaque.a = 1f;

        LMotion.Create(playerSprite.color, opaque, 0.25f)
            .WithEase(Ease.OutQuad)
            .Bind(x => playerSprite.color = x);
    }

    public void HideScoreVisual()
    {
        LMotion.Create(scoreGroup.alpha, 0, 0.25f)
            .WithEase(Ease.InQuad)
            .Bind(x => scoreGroup.alpha = x);

        var transparent = playerSprite.color;
        transparent.a = 0;

        LMotion.Create(playerSprite.color, transparent, 0.25f)
            .WithEase(Ease.InQuad)
            .Bind(x => playerSprite.color = x);
    }

    public void SetPlayerName(string newName)
    {
        playerName.text = newName;
    }

    public void SetMoney(int heldMoney)
    {
        playerMoney.text = heldMoney.ToString();

        var handle = LMotion.Create(heldMoney, heldMoney, 0f)
                        .BindToText(playerMoney, "{0:N0}");

        if (heldMoney < 0)
        {
            playerMoney.color = negativeMoneyColor;
        }
        //playerMoney.GetComponent<UIEffect>().enabled = false;
    }

    public void UpdateMoney(GameState state)
    {
        var assignedPlayerState = state.Players[assignedPlayerId];
        if (playerMoneyNumber == assignedPlayerState.EntityData.Money)
        {
            //Debug.Log($"!! Money is the same. {assignedPlayerState.EntityData.EntityName} has {assignedPlayerState.EntityData.Money}");
            return;
        }

        var moneyShine = playerMoney.GetComponent<UIEffect>();
        //Debug.Log($"state.GameRuleset.PointGoal = {state.GameRuleset.PointGoal} ???");
        if (moneyShine.enabled && assignedPlayerState.EntityData.Money < state.GameRuleset.PointGoal)
            playerMoney.GetComponent<UIEffect>().enabled = false;

        if (assignedPlayerState.EntityData.Money >= state.GameRuleset.PointGoal)
        {
            playerMoney.color = goalMoneyColor;
            playerMoney.GetComponent<UIEffect>().enabled = true;
        }
        else if (assignedPlayerState.EntityData.Money < 0)
            playerMoney.color = negativeMoneyColor;
        else
            playerMoney.color = Color.white;

        if (playerMoneyNumber < assignedPlayerState.EntityData.Money)
        {
            // Move this to EntityVisual / Animator
            //m_CheerForPlayer.RaiseEvent(assignedPlayerState); 
        }

        var handle = LMotion.Create(playerMoneyNumber, assignedPlayerState.EntityData.Money, 1f)
                        .BindToText(playerMoney, "{0:N0}");
        
        playerMoneyNumber = assignedPlayerState.EntityData.Money;
    }

    public void UpdateHealth(GameState state)
    {
        var assignedPlayerState = state.Players[assignedPlayerId];
        //playerMaxHP.text = $"/{assignedPlayerState.MaxHealth * assignedPlayerState.CurrentStatsModifier.maxHealthMultModifier + assignedPlayerState.CurrentStatsModifier.maxHealthFlatModifier}";
        playerMaxHP.text = $"/{assignedPlayerState.EntityData.MaxHealth}";

        if (playerHPNumber == assignedPlayerState.EntityData.Health)
        {
            //Debug.Log($"!! Health is the same.");
            return;
        }
        if (playerHPNumber > assignedPlayerState.EntityData.Health)
        {
            float damageTaken = playerHPNumber - assignedPlayerState.EntityData.Health;
            float shakeDuration = damageTaken / (float)assignedPlayerState.EntityData.MaxHealth;

            ShakePlayerSprite(shakeDuration);
        }

        var handle = LMotion.Create(playerHPNumber, assignedPlayerState.EntityData.Health, .5f)
                        //.WithEase(Ease.OutSine)
                        .BindToText(playerCurrentHP);

        playerHPNumber = assignedPlayerState.EntityData.Health;

        if (playerHPNumber == 0) UpdateEmotion(PlayerEmotion.Dead);
        else UpdateEmotion(PlayerEmotion.Normal); // or whatever its set to
    }
    
    public void UpdateEmotion(PlayerEmotion emotion)
    {
        // change player sprite to whatever
        var e = (int)emotion;
        playerSprite.sprite = playerEmotions[e];
    }

    public void UpdateExp(GameState state)
    {
        var assignedPlayerState = state.Players[assignedPlayerId];
        //playerExp.text = "[" + (int)assignedPlayerState.ReputationPoints + "/" + (int)assignedPlayerState.levelThreshold + "]";
        playerNextExp.text = $"/{(int)assignedPlayerState.EntityData.ExpThreshold}";

        if (playerExpNumber == assignedPlayerState.EntityData.Experience)
        {
            //Debug.Log($"!! Health is the same.");
            return;
        }

        var handle = LMotion.Create(playerExpNumber, (int)assignedPlayerState.EntityData.Experience, 1f)
                        .WithEase(Ease.OutCubic)
                        .BindToText(playerExp);

        playerExpNumber = (int)assignedPlayerState.EntityData.Experience;
    }

    public void UpdateLevel(GameState state)
    {
        var assignedPlayerState = state.Players[assignedPlayerId];
        //var lvl = assignedPlayerState.Level;
        var lvl = assignedPlayerState.EntityData.Level;

        if (lvl >= 10)
        {
            playerLevel.colorGradientPreset = levelColorGradients[levelColorGradients.Count - 1];
        }
        else
        {
            playerLevel.colorGradientPreset = levelColorGradients[lvl - 1];
        }

        playerLevel.text = "*\n" + assignedPlayerState.EntityData.Level;
        UpdateExp(state);
        //playerExp.text = "[" + (int)assignedPlayerState.ReputationPoints + "/" + (int)assignedPlayerState.levelThreshold + "]";
    }


    public void UpdateHeldStamps(GameState state)
    {
        var assignedPlayerState = state.Players[assignedPlayerId];
        var notObtainColor = Color.white - new Color(0, 0, 0, 0.75f);
        var stamps = assignedPlayerState.EntityData.Stamps;
        //Debug.Log($"assignedPlayerState = {assignedPlayerState}");

        if(Array.Exists(stamps, s => s is StampType.Green)) greenStamp.color = Color.white;
        else greenStamp.color = notObtainColor;

        if (Array.Exists(stamps, s => s is StampType.Red)) redStamp.color = Color.white;
        else redStamp.color = notObtainColor;

        if (Array.Exists(stamps, s => s is StampType.Blue)) blueStamp.color = Color.white;
        else blueStamp.color = notObtainColor;

        if (Array.Exists(stamps, s => s is StampType.Orange)) orangeStamp.color = Color.white;
        else orangeStamp.color = notObtainColor;

        //for (int i = 0; i < stamps.Length; i++)
        //{
        //    if (stamps[i] is not StampType.None) greenStamp.color = Color.white;
        //}
        /*
        foreach (Stamp.StampType s in assignedPlayerState.stamps)
        {
            Debug.Log(s);
            switch (s)
            {
                case Stamp.StampType.Green:
                    //greenStamp.enabled = true;
                    //greenStamp.color = greenStampColor;
                    greenStamp.color = Color.white;
                    break;
                case Stamp.StampType.Red:
                    //redStamp.enabled = true;
                    //redStamp.color = redStampColor;
                    redStamp.color = Color.white;
                    break;
                case Stamp.StampType.Blue:
                    //blueStamp.enabled = true;
                    //blueStamp.color = blueStampColor;
                    blueStamp.color = Color.white;
                    break;
                case Stamp.StampType.Orange:
                    //orangeStamp.enabled = true;
                    //orangeStamp.color = orangeStampColor;
                    orangeStamp.color = Color.white;
                    break;
            }
        }
        */
    }

    private void HideObtainedStamps(Stamp.StampType type)
    {
        switch (type)
        {
            case Stamp.StampType.Green:
                //greenStamp.enabled = false;
                greenStamp.color -= new Color(0, 0, 0, 0.75f);

                break;
            case Stamp.StampType.Red:
                //redStamp.enabled = false;
                redStamp.color -= new Color(0, 0, 0, 0.75f);
                break;
            case Stamp.StampType.Blue:
                //blueStamp.enabled = false;
                blueStamp.color -= new Color(0, 0, 0, 0.75f);
                break;
            case Stamp.StampType.Orange:
                //orangeStamp.enabled = false;
                orangeStamp.color -= new Color(0, 0, 0, 0.75f);
                break;
        }
    }

    public void ClearHeldStamps(GameState state)
    {
        var assignedPlayerState = state.Players[assignedPlayerId];
        foreach (Stamp.StampType s in assignedPlayerState.EntityData.Stamps)
        {
            HideObtainedStamps(s);
        }
    }

    // "More Info" stuffs
    public void UpdateInfoDiceNumbers(GameState state)
    {
        UpdateDiceStat(state, Action.WeaponType.Melee);
        UpdateDiceStat(state, Action.WeaponType.Gun);
        UpdateDiceStat(state, Action.WeaponType.Magic);
        UpdateDiceStat(state, Action.WeaponType.Speed);
    }

    public void UpdateDiceStat(GameState state, Action.WeaponType type)
    {
        var assignedPlayerState = state.Players[assignedPlayerId];
        var player = assignedPlayerState.EntityData;
        var ti = (int)type; // type index
        float statDieFlatMod = 0;
        float statDieMultMod = 1;

        if (type != Action.WeaponType.Speed)
        {
            statDieFlatMod = player.CurrentStatsModifier.dieModifiers[ti].finalResultAtkFlatModifier;
            statDieMultMod = player.CurrentStatsModifier.dieModifiers[ti].finalResultAtkMultModifier;
        }
        else
        {
            statDieFlatMod = player.CurrentStatsModifier.movementFlatModifier;
            statDieMultMod = player.CurrentStatsModifier.movementMultModifier;
        }

        var diceGradient = actionTypeGradients[ti];

        // Buffed gradient
        if (!(statDieFlatMod == 0 && statDieMultMod == 1)) diceGradient = actionTypeGradients[4];
        else if (!(statDieFlatMod == 0 && statDieMultMod == 1)) diceGradient = actionTypeGradients[5];

        DieConfig die = player.EntityStats.dieConfigs[(int)type];

        var start = 0;
        var end = 0;

        switch (type)
        {
            case Action.WeaponType.Melee:
                die = player.StrDie;
                start = 0;
                end = 6;
                break;
            case Action.WeaponType.Gun:
                die = player.DexDie;
                start = 6;
                end = 12;
                break;
            case Action.WeaponType.Magic:
                die = player.IntDie;
                start = 12;
                end = 18;
                break;
            case Action.WeaponType.Speed:
                die = player.SpdDie;
                start = 18;
                end = 24;
                break;
        }

        var faceIndex = 0;
        int baseFaceValue;
        int finalFaceValue;

        for (int i = start; i < end; i++)
        {
            baseFaceValue = die[faceIndex];
            finalFaceValue = (int)((baseFaceValue * statDieMultMod) + statDieFlatMod);

            //Debug.Log($"BASE | {type}[{faceIndex}] = {baseFaceValue}");
            //Debug.Log($"FINAL | {type}[{faceIndex}] = {finalFaceValue}");
            //Debug.Log($"CALC | ({baseFaceValue} x {statDieMultMod}) + {statDieFlatMod})");

            //playerInfoDiceNumber[i].colorGradientPreset = diceGradient;
            if (finalFaceValue > baseFaceValue) diceGradient = actionTypeGradients[4];
            else if (finalFaceValue < baseFaceValue) diceGradient = actionTypeGradients[5];
            else diceGradient = actionTypeGradients[ti];

            playerInfoDiceNumber[i].colorGradientPreset = diceGradient;

            playerInfoDiceNumber[i].text = $"{finalFaceValue}";

            faceIndex++;
        }

    }
    public void UpdateInfoInvItems(GameState state)
    {
        var assignedPlayerState = state.Players[assignedPlayerId];

        var player = assignedPlayerState.EntityData;
        Sprite playerItemSprite;

        for (int i = 0; i < player.InventoryLimit; i++)
        {
            //Debug.Log($"updating glance inventory {i}");
            if (i < player.Inventory.Count && player.Inventory[i] != null)
            {
                playerItemSprite = player.Inventory[i].itemSprite;

                playerInfoInvItems[i].sprite = playerItemSprite;
                playerInfoInvItems[i].enabled = true;
            }
            else
                playerInfoInvItems[i].enabled = false;
        }
    }
    
    public void UpdateMoneyInterest(GameState state)
    {
        var assignedPlayerState = state.Players[assignedPlayerId];

        var ratePercentage = assignedPlayerState.EntityData.CurrentStatsModifier.interestRate * 100;
        int interest = (int)(assignedPlayerState.EntityData.CurrentStatsModifier.interestRate * assignedPlayerState.EntityData.StorestockTotal);

        // change this to work with localized strings
        moneyInterestText.text = $"<color=#FFF5C6>Storestock Total: </color=><b>{assignedPlayerState.EntityData.StorestockTotal}<sprite=\"Coin Icon\" index=0></b>\r" +
                                 $"\n<color=#FFF5C6>{ratePercentage}% Interest: </color=> <b>+{interest}<sprite=\"Coin Icon\" index=0></b>";
    }

    public void RefreshActiveEffects(GameState state)
    {
        var assignedPlayerState = state.Players[assignedPlayerId];

        var activeEffects = assignedPlayerState.EntityData.ActiveEffects;

        DestroyAllActiveEffects();

        //Debug.Log("spawning");

        //heldItemHolders.Clear();
        var activeEffectsParentTransform = activeEffectsGridContainer.transform;

        foreach (var effect in activeEffects)
        {
            if (effect.OriginalItem.showAsEffect)
            {
                var indicator = Instantiate(effectIndicatorPrefab, activeEffectsGridContainer);
                indicator.GetComponent<ActiveEffectIndicatorHandler>().UpdateEffectInfo(effect);
            }
        }
    }

    private void DestroyAllActiveEffects()
    {
        // Gets rid of all the held item containers in the inventory UI

        //var inventoryParentTransform = inventoryGridContainer.transform;
        var activeEffectsParentTransform = activeEffectsGridContainer.transform;

        for (int i = activeEffectsParentTransform.childCount - 1; i >= 0; i--)
        {
            Destroy(activeEffectsParentTransform.GetChild(i).gameObject);
        }
    }

    public void ToggleCurrentPlayerEffect(bool isOn)
    {
        currentPlayerEffect.enabled = isOn;
    }

    public void ShakePlayerSprite(float duration)
    {
        var spriteTransform = playerPaletteLoader.gameObject.GetComponent<Transform>();
        var a = LMotion.Punch.Create(spriteTransform.localPosition.y, .1f, duration)
            //.WithFrequency(2)
            //.WithDampingRatio(0f)
            .BindToLocalPositionY(spriteTransform);

        var b = LMotion.Shake.Create(spriteTransform.localPosition.x, .05f, duration)
            //.WithFrequency(2)
            //.WithDampingRatio(0f)
            .BindToLocalPositionX(spriteTransform);
    }
}
