using System.Collections;
using System.Reflection;
using BeatSaberMarkupLanguage;
using CompCube_Models.Models.Map;
using CompCube.Extensions;
using CompCube.UI.BSML.Match;
using CompCube.Utils;
using Reactive;
using Reactive.BeatSaber;
using Reactive.Components;
using Reactive.Components.Basic;
using Reactive.Yoga;
using SongCore;
using UnityEngine;
using AnimationCurve = Reactive.AnimationCurve;
using Background = Reactive.BeatSaber.Components.Background;

namespace CompCube.UI.BSML.Components.Card;

public class CardCollection : ReactiveComponent
{
    public CCBeatmapData[] Data
    {
        get => _data.Value;
        set => _data.Value = value;
    }

    private State<CCBeatmapData[]> _data = null!;
    private AnimatedState<float> _marginSize = null!;

    private Repeater<CCBeatmapData, Card> _repeater = null!;

    public MapPickingViewController.State State
    {
        get => _state.Value;
        set => _state.Value = value;
    }

    private State<MapPickingViewController.State> _state = null!;

    public Action<CCBeatmapData?>? OnCardSelectionWasChanged { get; set; } = null;

    private Card[] Cards
    {
        get
        {
            var cells = typeof(Repeater<CCBeatmapData, Card>).GetField("_cells", BindingFlags.NonPublic | BindingFlags.Instance);

            return ((List<(CellContext<CCBeatmapData> Context, Card Cell)>) cells?.GetValue(_repeater))?.Select(i => i.Cell).ToArray()!;
        }
    }

    public Action<CCBeatmapData>? OnPlayButtonPressedCallback { get; set; } = null;
    public Action<CCBeatmapData>? OnDiscardButtonPressedCallback { get; set; } = null;

    public Color CardHoverColor
    {
        get => _cardHoverColor.Value;
        set => _cardHoverColor.Value = value;
    }

    private State<Color> _cardHoverColor = null!;

    public void DeselectAll(Card? filter = null)
    {
        Cards.Where(i =>
        {
            if (filter is null)
                return true;
            
            return i != filter;
        }).ForEach(i => i.IsSelected = false);
    }
    
    protected override GameObject Construct()
    {
        _data = Remember(Array.Empty<CCBeatmapData>());
        _marginSize = RememberAnimated(-5f, 400.ms, AnimationCurve.EaseInOutCubic);

        _state = Remember(MapPickingViewController.State.Discard);
        _cardHoverColor = Remember(Color.white);
        
        return new Background()
        {
            FlexController =
            {
                AlignContent = Align.Center,
                AlignItems = Align.Center,
                JustifyContent = Justify.Center,
            },
            
            Sprite = BeatSaberResources.Sprites.rectangle,
            Color = Color.clear,
            
            Do = x => x.WithPointerEvents(onEnter: _ => _marginSize.TargetValue = 4f,
                onLeave: _ =>
                {
                    if (Cards.Any(i => i.IsSelected))
                        return;
                                                        
                    _marginSize.TargetValue = -5f;
                }),
            
            Children =
            {
                new Repeater<CCBeatmapData, Card>()
                {
                    FlexController =
                    {
                        FlexDirection = FlexDirection.Row,
                        sGap = _marginSize.Map(x => new YogaVector(Math.Max(0, x), 0))
                    },
                    
                    sItems = _data.Map(x => x),
                    
                    SelectionMode = SelectionMode.None,
                    
                    ConstructCell = context =>
                    {
                        var card = new Card
                        {
                            FlexItem =
                            {
                                sMargin = _marginSize.Map(x => new YogaFrame(0, Math.Min(0f, x)))
                            },
                            
                            sBeatmapData = context.Map(x => x.Item),
                            sColor = context.Map(x => x.Item.MapCategory.GetColorFromCategory()),
                            Interactable = true,
                            sText = context.Map(x => x.Item.MapCategory.ToString()),
                            
                            OnSelect = (card) =>
                            {
                                DeselectAll(card);
                                
                                card.IsSelected = !card.IsSelected;

                                OnCardSelectionWasChanged?.Invoke(card.IsSelected ? card.BeatmapData : null);
                            },
                            
                            sCardHoverColor = _cardHoverColor.Map(x => x),
                            
                            sState = _state.Map(x => x),
                            IsSelected = false,
                            OnDiscardButtonPressedCallback = (beatmap) =>
                            {
                                DeselectAll();
                                OnDiscardButtonPressedCallback?.Invoke(beatmap);
                            },
                            OnPlayButtonPressedCallback = (beatmap) =>
                            {
                                DeselectAll();
                                OnPlayButtonPressedCallback?.Invoke(beatmap);
                            }
                        };

                        return card;
                    }
                }.Bind(ref _repeater),
            }
        }.Use();
    }
}