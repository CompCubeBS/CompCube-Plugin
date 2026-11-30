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

    public Action<CCBeatmapData?>? OnCardSelectionWasChanged { get; set; } = null;

    private Card[] Cards
    {
        get
        {
            var cells = typeof(Repeater<CCBeatmapData, Card>).GetField("_cells", BindingFlags.NonPublic | BindingFlags.Instance);

            return ((List<(CellContext<CCBeatmapData> Context, Card Cell)>) cells?.GetValue(_repeater))?.Select(i => i.Cell).ToArray()!;
        }
    }

    public void DeselectAll()
    {
        Cards.ForEach(i => i.IsSelected = false);
    }
    
    protected override GameObject Construct()
    {
        _data = Remember(Array.Empty<CCBeatmapData>());
        _marginSize = RememberAnimated(-5f, 400.ms, AnimationCurve.EaseInOutCubic);
        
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
                            
                            BeatmapData = context.Item,
                            sImage = context.Map(x => TextureHelpers.LoadSpriteFromBeatmapFileLocationFresh(x.Item.GetBeatmapLevel()!)),
                            sColor = context.Map(x => x.Item.MapCategory.GetColorFromCategory()),
                            Interactable = true,
                            sText = context.Map(x => x.Item.MapCategory.ToString()),
                            
                            OnSelect = (card) =>
                            {
                                DeselectAll();
                                
                                card.IsSelected = true;
                            },
                            
                            State = MapPickingViewController.State.Discard,
                            IsSelected = false,
                            OnDiscardButtonPressedCallback = null,
                            OnPlayButtonPressedCallback = null
                        };

                        return card;
                    }
                }.Bind(ref _repeater),
            }
        }.Use();
    }
}