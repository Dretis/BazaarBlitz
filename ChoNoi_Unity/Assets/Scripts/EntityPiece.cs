using Febucci.UI.Core;
using System;
using System.Collections.Generic;
using Core.Events;
using TMPro;
using Unity.VisualScripting;
using UnityEngine;
using Core;
using LitMotion;
using System.Collections;
using LitMotion.Extensions;

/// <summary>
/// Handles the visual aspects of a Player Baggie present on the board.
/// </summary>
public class EntityPiece : MonoBehaviour
{
    // TO-DO
    // - Remove all logic variables and functions
    // - Move animation functions/script into this?
    // - Rename to 'EntityVisual' or 'EntityOverworldVisual'
    private bool _hasInitialized;
    private GameplayTest _gameplayTest;

    [SerializeField] private TimelineSignalResponder _timelineSignalResponder;
    private MotionHandle _moveMotion;

    public enum State
    {
        Alive,
        Dead,
        Fighting,
        FightingParty,
        InsideVendor,
        Invulernable,
        DeathsRow,
    }

    //public bool isInDeathsRow = false; //replace this with the 'State' later

    public List<State> currentStates = new List<State>();
    public string entityName;
    public int id;
    public Color playerColor; // idk man
    public EntityInfo entityInfo; // Holds info about this specific being
    public SpriteRenderer playerSprite; // idk man
    public RuntimeAnimatorController combatAnimatorController; // DELETE THIS
    [SerializeField] private Animator _overworldAnimator;//_overworldAnimatorController; // DELETE THIS

    [Header("Player Score Info")]
    public int heldPoints = 0;
    public int health = 75;
    public int maxHealth = 75;

    [Space]
    [Range(1,99)]public int RenownLevel = 1; // Used to calculate the next level threshold.
    public float ReputationPoints = 0; // For enemies: how much rep they give on kill. For players: they're total exp
    //public float levelThreshold = 100;

    public List<Stamp.StampType> stamps = new List<Stamp.StampType>();

    [Header("Additional Info")]
    [Range(1, 10)] public int inventoryLimit = 8;
    [Range(0, 6)] public int storeCount = 0;
    public int storestockTotal = 0;

    [Header("Overworld Info")]
    //public int movementTotal;
    //public int movementLeft;

    public MapNode occupiedNode; // Node player is currently on
    public MapNode occupiedNodeCopy; // Node player's initial node at the start of the turn
    public MapNode previousNode = null; // Node player just walked on last turn. They can't go back this way.
    public int unspentLevelUpPoints = 0;
    public List<MapNode> traveledNodes = new List<MapNode>(); // Tracks the nodes the player has gone to

    public List<StoreManager> ownedStores = new List<StoreManager>();

    [Header("P Boat")]
    public PlayerPaletteLoader pBoatLoader;

    [Header("Particle Effects")]
    public GameObject dustCloud;
    public ParticleSystem coinDrop;
    public ParticleSystem coinSucking;
    public ParticleSystem levelUpRays;
    public ParticleSystem hitParticle;
    public ParticleSystem meleeAura;

    [Header("Visual Text Effects")]
    public TypewriterCore floatingDamageNumber;
    public TypewriterCore floatingHealingNumber;
    public TypewriterCore coinGainNumber;

    public Vector2 healingNumberInitialPos;

    [Header("Cosmetic Dice")]
    public GameObject moveDieCosmeticPrefab;
    public GameObject strDieCosmeticPrefab;
    public GameObject dexDieCosmeticPrefab;
    public GameObject intDieCosmeticPrefab;

    // Dice faces initialization.
    public DieConfig strDie => entityStats.dieConfigs[(int)EntityBaseStats.DieTypes.Strength];
    public DieConfig dexDie => entityStats.dieConfigs[(int)EntityBaseStats.DieTypes.Dex];
    public DieConfig intDie => entityStats.dieConfigs[(int)EntityBaseStats.DieTypes.Int];
    public DieConfig spdDie => entityStats.dieConfigs[(int)EntityBaseStats.DieTypes.Speed];

    [Header("Combat Info")]
    //public int combatSceneIndex = -1; // -1 indicates player is not in battle
    //public List<CombatManager> involvedCombatManagers = new List<CombatManager>();
    public bool isEnemy;
    public int favoredAttack;
    public float spawnRarityModifier = 1; // 1 (full odds) to 0 (never spawns), set to a decimal percent to make the enemy spawn less. 
    // Ex, 0.33 means the enemy is 3x rarer

    public EntityBaseStats entityStats = new();

    public List<Action> attackActions;
    public List<Action> defendActions;
    public CombatUIManager.FightingPosition fightingPosition; // Just for the combat, will change

    public GameStateEventChannelSO _gameStateEvent;

    private void Awake()
    {
        meleeAura.Stop();
        healingNumberInitialPos = floatingHealingNumber.transform.position;
    }

    public void Initialize(PlayerState ps)
    {
        _hasInitialized = true;
        //_gameplayTest = gt;
        //_timelineSignalResponder.Initialize(ps, gt);

        // Setup all the visual shit for this player in-game
        var colorPal = ps.CosmeticData.EntityPalette;
        var boatPal = ps.CosmeticData.BoatPalette;

        playerColor = colorPal[0];

        gameObject.GetComponent<PlayerPaletteLoader>().SetInspectorPalette(colorPal);
        dustCloud.GetComponent<PlayerPaletteLoader>().SetInspectorPalette(colorPal);

        // Boat Colors
        pBoatLoader.SetInspectorPalette(boatPal);

        //transform.position = ps.EntityData.InitialNode.transform.position;
        //transform.position = gt.BoardNodeManager.NodeDictionary[ps.EntityData.InitialNodeId].transform.position;
        var isInitialNode = BoardNodeManager.Instance.TryGetNode(ps.EntityData.InitialNodeId, out BoardNode node);
        if(isInitialNode)
            transform.position = node.transform.position;
    }

    private void DisplayEntityFromGameState(FrameGameState gameState)
    {
        //if(gameState.NewState.CurrPlayerId != id) return;
        // Safety guard: ignore empty states if Raised prematurely
        if (gameState.NewState.Players == null || gameState.NewState.Players.Length == 0) return;

        // One-time setup on the very first valid GameState
        //if (!_hasInitialized)
        //{
        //    if(gameState.NewState.Players.Length >= id)
        //        Initialize(gameState.NewState.Players[id]);
        //    else
        //        gameObject.SetActive(false);
        //    //_hasInitialized = true;
        //}
        //if (gameState.PrevState.Players is null || gameState.NewState.Players is null) return;
        //Debug.Log($"{gameObject.name} - PrevState.Players.Length = {gameState.PrevState.Players.Length} | NewState.Players.Length {gameState.NewState.Players.Length}");
        //if (gameState.PrevState.Players.Length <= 0 || gameState.NewState.Players.Length <= 0) return;
        //if (gameState.PrevState.Players.Length < id) return;
        //if (gameState.NewState.Players.Length < id) return;
        if (isEnemy) return; // temp
        if (!gameState.DidChangePhases()) return;
        var prevPlayer = gameState.PrevState.Players[id].EntityData;
        var newPlayer = gameState.NewState.Players[id].EntityData;

        if (gameState.NewState.GamePhase is GameplayTest.GamePhase.StartTurn)
        {
            //Debug.Log($"SetEntityVisualPostCombat | ID: {id} | Object = {this.gameObject.name} ");
            SetEntityVisualPostCombat(newPlayer);
        }

        if(gameState.PrevState.GamePhase is GameplayTest.GamePhase.EndTurn)
        {
            MoveEntityToNode(newPlayer);
        }

        if (gameState.NewState.Players[id].EntityData.Statuses.Contains(Status.Fighting))
        {
            dustCloud.gameObject.SetActive(true);
        }
        else
        {
            dustCloud.gameObject.SetActive(false);
        }

        if (gameState.NewState.CurrPlayerId == id)
        {
            if (gameState.PrevState.Players[id].EntityData.Money <
                gameState.NewState.Players[id].EntityData.Money)
            {
                var coinGain = gameState.NewState.Players[id].EntityData.Money - gameState.PrevState.Players[id].EntityData.Money;
                StartCoroutine(ShowCoinGainNumber(gameState.NewState, coinGain));

                var emission = coinSucking.emission;
                emission.rateOverTime = coinGain * 0.10f;
                if(coinSucking.isPlaying) coinSucking.Stop();
                coinSucking.Play();
            }

            if (gameState.PrevState.Players[id].EntityData.Money >
                gameState.NewState.Players[id].EntityData.Money)
            {
                var coinLoss = gameState.PrevState.Players[id].EntityData.Money - gameState.NewState.Players[id].EntityData.Money;

                var coinLossNum = new ParticleSystem.Burst(0f, coinLoss * 0.05f);
                coinDrop.emission.SetBurst(0, coinLossNum);
                if (coinDrop.isPlaying) coinDrop.Stop();
                coinDrop.Play();
            }

            if (gameState.PrevState.GamePhase is GameplayTest.GamePhase.PickDirection)
            {

            }
            //if (prevPlayer.OccupiedNodeId != newPlayer.OccupiedNodeId)
            if (gameState.PrevState.GamePhase is GameplayTest.GamePhase.MoveAround)
            {
                MoveEntityToNode(gameState.NewState.Players[id].EntityData);
            }

            // Cutscenes
            if (gameState.BuildStoreCutsceneStarted())
            {
                playerSprite.flipX = false;
            }
        }
    }
    #region Animation Region
    private void AnimateEntityFromGameState(FrameGameState gameState)
    {
        if (!_hasInitialized) return;
        if (!gameState.DidChangePhases()) return;

        var prevPlayer = gameState.PrevState.Players[id].EntityData;
        var newPlayer = gameState.NewState.Players[id].EntityData;

        if (gameState.NewState.CurrPlayerId == id)
        {
            // Current Player-specific Animation
            if (gameState.PrevState.GamePhase is GameplayTest.GamePhase.ItemSelection)
            {
                SetAnimatorSpeed(gameState.NewState.Players[id].EntityData.CurrentStatsModifier);
            }

            if (gameState.NewState.GamePhase is GameplayTest.GamePhase.InitialTurnMenu)
            {
                // reset to idle
                if (newPlayer.Health != 0) _overworldAnimator.SetBool("IsDead", false);
                _overworldAnimator.SetTrigger("ToIdle");
                _overworldAnimator.SetBool("Dice Rolling", false);
                _overworldAnimator.SetBool("Dice Thrown", false);
                _overworldAnimator.SetBool("Moving", false);
            }

            if (gameState.NewState.GamePhase is GameplayTest.GamePhase.RollDice)
            {
                _overworldAnimator.SetBool("Dice Rolling", true);
            }

            if (gameState.PrevState.GamePhase is GameplayTest.GamePhase.RollDice &&
                gameState.NewState.GamePhase is GameplayTest.GamePhase.PickDirection)
            {
                // Player rolled for move
                AnimateDiceIsThrown(gameState.NewState.MoveDieRoll);
            }
        }
        else
        {
            // Non-Current
        }

        if (gameState.NewState.GamePhase is GameplayTest.GamePhase.StartTurn)
        {
            //ShowBuffAura(gameState.NewState.Players[id].EntityData.CurrentStatsModifier);
            //SetAnimatorSpeed(gameState.NewState.Players[id].EntityData.CurrentStatsModifier);
            //if(prevPlayer.Health != 0) _overworldAnimator.SetBool("IsDead", false);
            _overworldAnimator.SetTrigger("ToIdle");
            _overworldAnimator.SetBool("Dice Rolling", false);
            _overworldAnimator.SetBool("Dice Thrown", false);
            _overworldAnimator.SetBool("Moving", false);
        }
        // Generic
        if (prevPlayer.Money < newPlayer.Money)
        {
            AnimateCheer();
        }
        if (gameState.PrevState.Players[id].EntityData.Health > gameState.NewState.Players[id].EntityData.Health 
            && newPlayer.Health <= 0)
        {
            // Death animation
            Debug.Log($"Player {id} - dead");
            AnimatePlayerDeath();
        }
        // prevent changes right as the cutscene plays
        if (gameState.NewState.GamePhase is GameplayTest.GamePhase.IncidentHappening) return;
        if (gameState.PrevState.GamePhase is GameplayTest.GamePhase.IncidentHappening) 
        {
            SetAnimatorSpeed(gameState.NewState.Players[id].EntityData.CurrentStatsModifier);
        }

        if (prevPlayer.Health < newPlayer.Health)
        {
            var healthDiff = prevPlayer.Health - newPlayer.Health;
            AnimateHealingOnPlayer(healthDiff);

        }

        //if (gameState.PrevState.Players[id].EntityData.Health > gameState.NewState.Players[id].EntityData.Health 
        //    && newPlayer.Health <= 0)
        //{
        //    // Death animation
        //    Debug.Log($"Player {id} - dead");
        //    AnimatePlayerDeath();
        //}
    }

    private void AnimatePlayerDeath()
    {
        _overworldAnimator.SetBool("IsDead", true);
        _overworldAnimator.SetTrigger("ToDeath");
        //throw new NotImplementedException();
    }

    private void SetAnimatorSpeed(EntityStatsModifiers csm)
    {
        _overworldAnimator.speed = 1;

        if (csm.movementMultModifier > 1.25f)
        {
            _overworldAnimator.speed += csm.movementMultModifier * 0.75f;
        }

        if (csm.movementFlatModifier > 0)
        {
            _overworldAnimator.speed += csm.movementFlatModifier * 0.125f;
        }
        //else meleeAura.Stop();
        //if(csm.)
        //throw new NotImplementedException();
    }

    private void ShowBuffAura(EntityStatsModifiers csm)
    {
        if (csm.dieModifiers[0].finalResultAtkFlatModifier > 0 ||
            csm.dieModifiers[0].finalResultAtkMultModifier > 1)
        {
            Debug.Log("Feel my aura STR BUFF");
            meleeAura.Play();
        }
        else meleeAura.Stop();
        //if(csm.)
        //throw new NotImplementedException();
    }

    private void AnimateDiceIsThrown(int roll)
    {
        _overworldAnimator.SetBool("Dice Thrown", true);
        // Get current animation 
        var state = _overworldAnimator.GetCurrentAnimatorStateInfo(0);

        // Send in the duration of the dice throw animation to eventually reset to idle animation
        StartCoroutine(AnimateToBoingAnimAfter(state.length)); // placeholder, change later
    }

    private IEnumerator AnimateToBoingAnimAfter(float duration)
    {
        yield return new WaitForSeconds(duration);

        ResetToAnim("ToBoing");
    }
    private void ResetToAnim(string trigger)
    {
        _overworldAnimator.SetTrigger(trigger);
        _overworldAnimator.SetBool("Dice Rolling", false);
        _overworldAnimator.SetBool("Dice Thrown", false);
        _overworldAnimator.SetBool("Moving", true);
    }

    private void AnimateExtendCheer()
    {
        _overworldAnimator.SetBool("Dice Rolling", false);
        _overworldAnimator.SetTrigger("ToCheer");
        _overworldAnimator.SetBool("Extend Cheer", false);
    }
    private void AnimateCheer()
    {
        _overworldAnimator.SetBool("Dice Rolling", false);
        _overworldAnimator.SetTrigger("ToCheer");
        _overworldAnimator.SetBool("Extend Cheer", true);
    }

    private void AnimateDamageTakenOnPlayer(int damageTaken)
    {
        _overworldAnimator.SetTrigger("TakeDamage");

        hitParticle.Play();
        StartCoroutine(ShowDamageNumber(damageTaken));
    }
    private void AnimateHealingOnPlayer(int healthDiff)
    {
        //hitParticle.Play();
        StartCoroutine(ShowHealingNumber(healthDiff));
    }
    #endregion Animation Region
    private IEnumerator ShowDamageNumber(int damageTaken)
    {
        damageTaken *= -1;
        var damageLocalScale = floatingDamageNumber.GetComponent<RectTransform>().localScale;
        damageLocalScale = Vector3.zero;

        LMotion.Create(damageLocalScale, Vector3.one, 0.2f)
            .WithEase(Ease.OutBack)
            .Bind(x => damageLocalScale = x);

        floatingDamageNumber.ShowText($"{damageTaken}!");

        yield return new WaitForSeconds(.5f);

        LMotion.Create(damageLocalScale, Vector3.zero, 0.5f)
            .WithEase(Ease.OutQuad)
            .Bind(x => damageLocalScale = x);

        floatingDamageNumber.StartDisappearingText();
        yield return null;
    }
    private IEnumerator ShowHealingNumber(int healingValue)
    {
        healingValue *= -1;
        var healingLocalScale = floatingHealingNumber.GetComponent<RectTransform>().localScale;
        var healingTransform = floatingHealingNumber.GetComponent<RectTransform>();

        healingLocalScale = Vector3.zero;

        LMotion.Create(healingLocalScale, Vector3.one, 0.5f)
            .WithEase(Ease.OutBack)
            .Bind(x => healingLocalScale = x);

        LMotion.Create(healingNumberInitialPos - new Vector2(0, 20), healingNumberInitialPos + new Vector2(0, 15), 1f)
            .WithEase(Ease.OutBack)
            .BindToAnchoredPosition(healingTransform);

        floatingHealingNumber.ShowText($"+{healingValue}!");

        yield return new WaitForSeconds(.75f);

        LMotion.Create(healingLocalScale, Vector3.zero, 0.5f)
            .WithEase(Ease.OutQuad)
            .Bind(x => healingLocalScale = x);

        floatingHealingNumber.StartDisappearingText();
        yield return null;
    }

    private void SetEntityVisualPostCombat(EntityData ed)
    {
        if (ed.EntityType is EntityType.Player)// !ed.IsEnemy) // temp
        {
            if (ed.Statuses.Contains(Status.Fighting) || ed.Statuses.Contains(Status.FightingParty))
            {
                // In combat, dust cloud around players
                Debug.Log($"{ed.EntityName} is still in combat");
                dustCloud.gameObject.SetActive(true);
                //dustCloud.Play();
            }
            else dustCloud.gameObject.SetActive(false);

            floatingDamageNumber.ShowText("");
            coinGainNumber.ShowText("");
        }
    }

    private void MoveEntityToNode(EntityData ed)
    {
        //if (_gameplayTest.BoardNodeManager.NodeDictionary.TryGetValue(ed.OccupiedNodeId, out BoardNode nodeObject))
        if (BoardNodeManager.Instance.TryGetNode(ed.OccupiedNodeId, out BoardNode node))
        {
            if (_moveMotion.IsPlaying()) _moveMotion.Complete();

            _moveMotion = LMotion.Create(transform.position, node.transform.position, 0.25f)
                .WithEase(Ease.OutQuint)
                //.WithEase(Ease.OutBack)
                .BindToPosition(transform);

            //Debug.Log($"EntityVisual | Current player moved to {nodeObject}");
        }
    }
    private IEnumerator ShowCoinGainNumber(GameState state, int coinGain)
    {
        EntityData ed = state.Players[id].EntityData;
        var coinGainLocalScale = coinGainNumber.GetComponent<RectTransform>().localScale;
        coinGainLocalScale = Vector3.zero;

        LMotion.Create(coinGainLocalScale, Vector3.one, 0.2f)
            .WithEase(Ease.OutBack)
            .Bind(x => coinGainLocalScale = x);

        if (!(ed.Money >= state.GameRuleset.PointGoal))
        {
            coinGainNumber.ShowText($"+{coinGain}<sprite=\"Coin Icon\" index=0> ");
        }
        //entity.coinGainNumber.ShowText($"+{coinGain}<sprite=\"Coin Icon\" index=0> ");

        yield return new WaitForSeconds(1f);

        LMotion.Create(coinGainLocalScale, Vector3.zero, 0.5f)
            .WithEase(Ease.OutQuad)
            .Bind(x => coinGainLocalScale = x);

        coinGainNumber.StartDisappearingText();
        yield return null;
    }

    private void OnEnable()
    {
        _gameStateEvent.OnEventRaised += DisplayEntityFromGameState;
        _gameStateEvent.OnEventRaised += AnimateEntityFromGameState;
    }

    private void OnDisable()
    {
        _gameStateEvent.OnEventRaised -= DisplayEntityFromGameState;
        _gameStateEvent.OnEventRaised -= AnimateEntityFromGameState;
    }

    public EntityStatsModifiers currentStatsModifier;

    public List<ItemStats> inventory = new();
    public List<int> lootOdds;

    [Serializable, Inspectable]
    public class ActiveEffect
    {
        public ItemStats originalItem;
        public int turnsRemaining;
        public bool isPermanent;
        public bool clearAfterCombat;
    }

    [SerializeField]
    public List<ActiveEffect> activeEffects = new();

    [Header("Blessing Category Count")]
    public List<int> blessingCategoryCounter; // 0 = wealth, 1 = power, 2 = speed

    [Header("Broadcast On Event Channels")]
    public PlayerEventChannelSO m_RefreshedActiveEffects;

    #region Item Active Effect Functions
    /// <summary>
    /// Add a specified item to this player's list of active stat modifier effects
    /// </summary>
    /// <param name="duration"></param>
    /// <param name="item"></param>
    public void AddItemToActiveEffects(int duration, ItemStats item)
    {

        var sameEffect = activeEffects.Find(activeEffect => (UnityEngine.Object) activeEffect.originalItem == item);

        // Refresh effect if same item has been used before. Otherwise, add new effect.
        if (sameEffect != null && !item.CanStack)
        {
            sameEffect.turnsRemaining = duration;
        }
        else
        {
            activeEffects.Add(new ActiveEffect
            {
                originalItem = item,
                turnsRemaining = duration,
                isPermanent = item.IsPermanent,
                clearAfterCombat = item.ClearAfterCombat,
            });
        }
    }

    /// <summary>
    /// Tick down active effects by one turn and recalculate this player's stat modifiers
    /// </summary>
    public void UpdateStatModifiers()
    {
        TickDownActiveEffects();
        RefreshStatModifiers();
    }

    public void UpdateStatModifier(ActiveEffect effect)
    {
        TickDownActiveEffect(effect);
        RefreshStatModifiers();
    }

    public void RefreshStatModifiers()
    {
        currentStatsModifier = new EntityStatsModifiers();

        foreach (var item in activeEffects)
        {
            currentStatsModifier = item.originalItem.ApplyStatModChanges(currentStatsModifier, item.originalItem.Duration - item.turnsRemaining);
        }

        m_RefreshedActiveEffects.RaiseEvent(this);
    }

    private void TickDownActiveEffects()
    {
        for (int i = 0; i < activeEffects.Count; i++)
        {
            activeEffects[i].turnsRemaining--;

            if ((activeEffects[i].turnsRemaining < 0) && !activeEffects[i].isPermanent)
            {
                activeEffects.RemoveAt(i);
                i--;
            }
        }
    }

    private void TickDownActiveEffect(ActiveEffect effect)
    {
        var effectIndex = activeEffects.FindIndex(activeEffect => activeEffect.originalItem == effect.originalItem);
        if (effectIndex != -1)
        {
            activeEffects[effectIndex].turnsRemaining--;

            if (activeEffects[effectIndex].turnsRemaining < 0 && !activeEffects[effectIndex].isPermanent)
            {
                activeEffects.RemoveAt(effectIndex);
            }
        }
        else
        {
            Debug.Log("Effect not found");
        }
    }

    public void ClearAfterCombatActiveEffects()
    {
        for (int i = 0; i < activeEffects.Count; i++)
        {
            if (activeEffects[i].clearAfterCombat)
            {
                activeEffects.RemoveAt(i);
                i--;
            }
        }

        RefreshStatModifiers();
    }

    public void RemoveItemEffectOnUse(HashSet<string> itemNames)
    {
        List<EntityPiece.ActiveEffect> effectsToRemove = new List<EntityPiece.ActiveEffect>();

        foreach (var effect in activeEffects)
        {
            if (itemNames.Contains(effect.originalItem.itemName))
            {
                Debug.Log(effect.originalItem.name + "'s effect is removed!");
                effectsToRemove.Add(effect);
            }
        }

        activeEffects.RemoveAll(effect => effectsToRemove.Contains(effect));
        RefreshStatModifiers();
    }
    #endregion

    // Start is called before the first frame update
    void Start()
    {
        if (playerSprite != null && !this.TryGetComponent<PlayerPaletteLoader>(out var paletteLoader))
        {
            playerSprite.color = playerColor;
        }
        /*
        if (occupiedNode != null)
        {
            transform.position = occupiedNode.transform.position;
            occupiedNodeCopy = occupiedNode;
            traveledNodes.Add(occupiedNode);
        }
        */
    }

    public void CalculateStorestockTotal()
    {
        var finalItemPrice = 0;
        storestockTotal = 0;

        foreach (var store in ownedStores)
        {
            foreach(var item in store.storeInventory)
            {
                if (item == null) return; 

                finalItemPrice = (int)(item.basePrice * store.storePriceMultiplier);
                storestockTotal += finalItemPrice;
            }
        }

        Debug.Log($"Calulcated Storestock Total = {storestockTotal}");
    }

    // for use on enemies
    public void resetStats() {

        for (int l = RenownLevel; l > 1; l--) {
            for (int i = 0; i < 6; i++) {
                strDie.dieFaces[i] -= 1;
            }
            for (int i = 0; i < 6; i++) {
                dexDie.dieFaces[i] -= 1;
            }
            for (int i = 0; i < 6; i++) {
                intDie.dieFaces[i] -= 1;
            }
        }
        
        RenownLevel = 1;

    }

    public void raiseAllStats() {



        for (int i = 0; i < 6; i++) {
            strDie.dieFaces[i] += 1;
        }
        for (int i = 0; i < 6; i++) {
            dexDie.dieFaces[i] += 1;
        }
        for (int i = 0; i < 6; i++) {
            intDie.dieFaces[i] += 1;
        }
        
    }
}
