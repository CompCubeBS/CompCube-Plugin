using CompCube_Models.Models.Map;
using CompCube.UI.BSML.Components.Card;
using CompCube.UI.BSML.Components.CustomLevelBar;
using Reactive;
using Reactive.BeatSaber;
using Reactive.BeatSaber.Components;
using Reactive.Yoga;
using SongCore;
using TMPro;
using UnityEngine;
using static CompCube.UI.BSML.Match.MapPickingViewController;

namespace CompCube.UI.BSML.Match;

public class MapPickingView : ReactiveComponent
{
    public CCBeatmapData[] Beatmaps
    {
        get => _beatmapList.Value;
        set => _beatmapList.Value = value;
    }
    
    private State<CCBeatmapData[]> _beatmapList = null!; 

    private State<CCBeatmapData?> _activeBeatmap = null!;

    public CCBeatmapData? ActiveBeatmap
    {
        get => _activeBeatmap.Value;
        set => _activeBeatmap.Value = value;
    }
    
    public Action<CCBeatmapData>? OnBeatmapSelected { get; set; }

    public State CurrentState
    {
        get => _currentState.Value;
        set => _currentState.Value = value;
    }

    private State<State> _currentState = null!;

    public Color CardHoverColor
    {
        get => _cardHoverColor.Value;
        set => _cardHoverColor.Value = value;
    }

    private State<Color> _cardHoverColor = null!;
    
    public Action<CCBeatmapData>? OnPickButtonPressed { get; set; }
    
    public Action<CCBeatmapData>? OnDiscardButtonPressed { get; set; }
    
    public Action? OnHoldButtonPressed { get; set; }
    
    protected override GameObject Construct()
    {
        _activeBeatmap = Remember(null as CCBeatmapData);
        _activeBeatmap.AddCallback(x => OnBeatmapSelected?.Invoke(x));
        
        _beatmapList = Remember(new CCBeatmapData[]{});

        _currentState = Remember(State.Discard);

        _cardHoverColor = Remember(Color.white);
        
        CardCollection collection = null!;
        
        _currentState.AddCallback(_ => collection?.DeselectAll());

        var songDetailViewDimState = RememberAnimated(0f, 100.ms);

        return new Layout()
        {
            FlexController =
            {
                AlignContent = Align.Center,
                AlignItems = Align.Center,
                JustifyContent = Justify.Center,
                
                FlexDirection = FlexDirection.Column,
                Gap = 5f
            },
            
            Children =
            {
                new Layout()
                {
                    FlexController =
                    {
                        AlignItems = Align.Center,
                        AlignContent = Align.Center,
                        JustifyContent = Justify.Center,
                        
                        FlexDirection = FlexDirection.Column,
                        
                        Gap = 2f
                    },
                    
                    Children =
                    {
                        new SongDetailView()
                        {
                            sBeatmap = _activeBeatmap.Map(x =>
                            {
                                songDetailViewDimState.TargetValue = x is null ? 0f : 1f;
                        
                                return x;
                            }),
                            WithinLayoutIfDisabled = true
                        },
                    }
                }.With(x =>
                {
                    var g = x.Content.AddComponent<CanvasGroup>();
                    
                    songDetailViewDimState.AddCallback(a => g.alpha = a);
                }),
                
                new Layout()
                {
                    FlexController =
                    {
                        FlexDirection = FlexDirection.Column,
                        Gap = 2f,
                        
                        AlignContent = Align.Center,
                        AlignItems = Align.Center,
                        JustifyContent = Justify.Center,
                    },
                    
                    Children =
                    {
                        new CardCollection()
                        {
                            OnCardSelectionWasChanged = (beatmap) =>
                            {
                                _activeBeatmap.Value = beatmap;
                                OnBeatmapSelected?.Invoke(beatmap);
                            },
                            
                            OnDiscardButtonPressedCallback = (beatmap) => OnDiscardButtonPressed?.Invoke(beatmap),
                            OnPlayButtonPressedCallback = (beatmap) => OnPickButtonPressed?.Invoke(beatmap),
                            
                            sData = _beatmapList.Map(x => x),
                            
                            sState = _currentState.Map(x => x),
                            
                            sCardHoverColor = _cardHoverColor.Map(x => x)
                        }.Bind(ref collection),
                        
                        new BsTextButton()
                        { 
                            Text = "Hold",
                            sEnabled = _currentState.Map(x => x is State.Discard),
                            FlexItem =
                            {
                                Size = new YogaVector(26, 7)
                            },
                                    
                            OnClick = () => OnHoldButtonPressed?.Invoke()
                        }
                    }
                }
            }
        }.Use();
    }
}