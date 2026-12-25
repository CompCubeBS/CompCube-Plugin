using System.Collections;
using CompCube_Models.Models.Map;
using CompCube_Models.Models.Packets.ServerPackets;
using CompCube.Extensions;
using CompCube.Game.MatchState;
using CompCube.Interfaces;
using CompCube.UI.BSML.EarlyLeaveWarning;
using CompCube.UI.BSML.Modal;
using CompCube.UI.Sound;
using CompCube.Utils;
using HMUI;
using Reactive;
using Reactive.BeatSaber;
using Reactive.BeatSaber.Components;
using Reactive.Yoga;
using SiraUtil.Logging;
using TMPro;
using UnityEngine;
using Zenject;

namespace CompCube.UI.BSML.Match;

public class MapPickingViewController : ViewController, IInitializable, IDisposable
{
    [Inject] private readonly SharedCoroutineStarter _coroutineStarter = null!;
    [Inject] private readonly IServerListener _serverListener = null!;
    [Inject] private readonly BottomScreenMatchStateViewController _bottomScreenMatchStateViewController = null!;
    [Inject] private readonly MatchStateManager _matchStateManager = null!;
    [Inject] private readonly MatchBeatmapManager _matchBeatmapManager = null!;

    [Inject] private readonly SoundEffectManager _soundEffectManager = null!;
    
    [Inject] private readonly SiraLog _siraLog = null!;
    
    private MapPickingView _mapPickingView = null!;
    private ExplinationLabel _explinationLabel = null!;

    private bool _isShowingFinalCards = false;

    public event Action<CCBeatmapData>? OnBeatmapCardSelected;
    
    private void Awake()
    {
        new MapPickingView().Bind(ref _mapPickingView).Use(transform);
        new ExplinationLabel().Bind(ref _explinationLabel).Use(transform);

        _mapPickingView.OnBeatmapSelected = (beatmap) =>
        {
            if (beatmap is null)
            {
                _soundEffectManager.CrossfadeToDefault();
                return;
            }
            
            _soundEffectManager.PlayBeatmapLevelPreview(beatmap.GetBeatmapLevel()!);
            SetBeatmap(beatmap);
            _mapPickingView.Beatmaps = _matchBeatmapManager.AvailablePicks.ToArray();
            OnBeatmapCardSelected?.Invoke(beatmap);
        };
        
        _mapPickingView.OnDiscardButtonPressed = (beatmap) =>
        {
            if (_mapPickingView.ActiveBeatmap is null)
                return;
            
            _matchBeatmapManager.DiscardMap(beatmap);
            SetBeatmap(null);
            _mapPickingView.Beatmaps = _matchBeatmapManager.AvailablePicks.ToArray();
        };

        _mapPickingView.OnHoldButtonPressed = () =>
        {
            _matchBeatmapManager.SkipDiscardingMaps();
            SetStates(State.PostDiscard);
            _mapPickingView.Beatmaps = _matchBeatmapManager.AvailablePicks.ToArray();

            _bottomScreenMatchStateViewController.Timer = null;
        };

        _mapPickingView.OnPickButtonPressed = (beatmap) =>
        {
            _bottomScreenMatchStateViewController.Timer = null;
            _matchBeatmapManager.SelectBeatmap(beatmap);
        };
    }

    private void SetStates(State state)
    {
        _explinationLabel.State = state;
        _mapPickingView.CurrentState = state;
    }

    private void SetBeatmap(CCBeatmapData? beatmap)
    {
        if (beatmap is null)
        {
            _explinationLabel.Show = true;
            _mapPickingView.ActiveBeatmap = null;
            return;
        }

        _explinationLabel.Show = false;
        _mapPickingView.ActiveBeatmap = beatmap;
    }

    public void Initialize()
    {
        _serverListener.OnMatchCreated += HandleMatchCreated;
        _serverListener.OnPickPhaseStarted += HandlePickPhaseStarted;
        _serverListener.OnCardsUpdated += HandleCardsUpdated;
    }

    private void HandleCardsUpdated(UpdateCardsPacket packet)
    {
        SetBeatmap(null);
        
        _isShowingFinalCards = true;
        _bottomScreenMatchStateViewController.Timer = null;
        
        DownloadingBeatmapsModal.CreateOnTransformAndDownloadBeatmaps(transform,
            packet.Maps.Select(i => i.Hash).ToArray(),
            () =>
            {
                _mapPickingView.Beatmaps = packet.Maps;
                
                SetStates(State.PostDiscard);
                
                _bottomScreenMatchStateViewController.Timer = new(TimeSpan.FromSeconds(5), "Discard Phase", () =>
                {
                    _isShowingFinalCards = false;
                });
            });
    }

    private void HandlePickPhaseStarted(StartPickPhasePacket packet)
    {
        SetBeatmap(null);
        
        _coroutineStarter.Run(Yeah());
        return;

        IEnumerator Yeah()
        {
            yield return new WaitForSeconds(1f);
            
            yield return new WaitUntil(() => !_isShowingFinalCards);
            
            PhasePopupModal.CreateOnTransform(transform, "Pick Phase", $"{(packet.IsOwnPick ? _matchStateManager.Self : _matchStateManager.Opponent).GetFormattedUserName()}'s Pick");
        
            SetStates(packet.IsOwnPick ? State.Pick : State.OtherPlayerPick);
        
            _mapPickingView.Beatmaps = packet.AvailableMaps;
            SetBeatmap(null);
            
            var user = _matchStateManager.Self;

            if (!packet.IsOwnPick)
                user = _matchStateManager.Opponent;
        
            _bottomScreenMatchStateViewController.Timer = new BottomScreenMatchStateViewController.MatchTimerData(TimeSpan.FromSeconds(30), $"Pick Phase\n<size=50%>{user.GetFormattedUserName()}'s Pick</size>", () =>
            {
                _matchBeatmapManager.SelectBeatmap(_matchBeatmapManager.AvailablePicks.First());
            });
        }
    }

    private void HandleMatchCreated(MatchCreatedPacket packet)
    {
        _coroutineStarter.Run(StartMapDownloadAndPopulateData());
        return;

        IEnumerator StartMapDownloadAndPopulateData()
        {
            yield return new WaitUntil(() => _mapPickingView != null);

            SetBeatmap(null);
            SetStates(State.Discard);
            _mapPickingView.CardHoverColor =
                (_matchStateManager.IsRedTeam ? Constants.RedTeamColor : Constants.BlueTeamColor) + new Color(0.15f, 0.15f, 0.15f, 1f);

            var canContinue = false;
            
            DownloadingBeatmapsModal.CreateOnTransformAndDownloadBeatmaps(transform,
                packet.InitialMaps.Select(i => i.Hash).ToArray(),
                () => canContinue = true);
            
            yield return new WaitUntil(() => canContinue);
            
            _bottomScreenMatchStateViewController.Timer = new(TimeSpan.FromSeconds(30), "Discard Phase",
                () =>
                {
                    _matchBeatmapManager.SkipDiscardingMaps();
                });
            
            _mapPickingView.Beatmaps = packet.InitialMaps;
            
            yield return new WaitUntil(() => isActivated && !isInTransition);
            
            PhasePopupModal.CreateOnTransform(transform, "Discard Phase!");
        }
    }

    public void Dispose()
    {
        _serverListener.OnMatchCreated -= HandleMatchCreated;
        _serverListener.OnPickPhaseStarted -= HandlePickPhaseStarted;
    }
    
    public enum State
    {
        Discard,
        PostDiscard,
        Pick,
        OtherPlayerPick
    }
}

internal class ExplinationLabel() : ReactiveComponent
{
    private State<MapPickingViewController.State> _state = null!;
    
    private State<bool> _enabled = null!;

    public bool Show
    {
        get => _enabled.Value;
        set => _enabled.Value = value;
    }

    public MapPickingViewController.State State
    {
        get => _state.Value;
        set => _state.Value = value;
    }

    protected override GameObject Construct()
    {
        _state = Remember(MapPickingViewController.State.Discard);
        _enabled = Remember(true);

        return new Layout()
        {
            FlexController =
            {
                FlexDirection = FlexDirection.Column,
                AlignContent = Align.Center,
                AlignItems = Align.Center,
                JustifyContent = Justify.Center,
            },
            
            Children =
            {
                new Label()
                {
                    FlexItem =
                    {
                        Position = new YogaFrame(-20, 0)
                    },
                    
                    sEnabled = _enabled.Map(x => x),
                    sText = _state.Map(GetTextFromState),
                    Alignment = TextAlignmentOptions.Midline,
                    FontStyle = FontStyles.Italic,
                    Color = BeatSaberStyle.TextColor
                }
            }
        }.Use();
    }
    
    private string GetTextFromState(MapPickingViewController.State state) => state switch
    {
        MapPickingViewController.State.Discard => "Discard up to two maps you do not want to play!",
        MapPickingViewController.State.PostDiscard => "These are your cards for this match!\nWhen it's your turn, you can pick a card to go head-to-head against your opponent",
        MapPickingViewController.State.Pick => "Pick a card to play head-to-head against your opponent",
        MapPickingViewController.State.OtherPlayerPick => "Waiting for opponent to pick a card...",
        _ => "!Not defined!"
    };
}