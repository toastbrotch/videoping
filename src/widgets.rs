//! Custom widgets: range slider, animation controls, clip timeline, small toggles.

use crate::state::{AnimParam, ClipTransport, LoopMode, Mix, MixType, PlayMode, Speed};
use egui::{pos2, vec2, Color32, Rect, Sense, Stroke, StrokeKind, Ui, Vec2};

/// Accent color (selected buttons, limiters, range sliders, effect checkbox): muted plum #8B4A87,
/// chosen to sit in the hue gap furthest away from the layer colors (blue, green, orange).
pub const ACCENT: Color32 = Color32::from_rgb(0x8B, 0x4A, 0x87);

/// Contrast of the greys (config tab → display): false = normal, true = high.
static HIGH_CONTRAST: std::sync::atomic::AtomicBool = std::sync::atomic::AtomicBool::new(false);

pub fn high_contrast() -> bool {
    HIGH_CONTRAST.load(std::sync::atomic::Ordering::Relaxed)
}

/// Every grey the ui paints itself goes through here: `v` is the grey as designed for normal
/// contrast. With high contrast the foreground greys (text, icons, lines, outlines: 75 and up) move
/// 40 % of the way to white; the dark fills stay, so the steps between them stay too.
/// The colors (layers, plum, red) never go through it.
pub fn gray(v: u8) -> Color32 {
    if high_contrast() && v >= 75 {
        Color32::from_gray(v + ((255 - v) as f32 * 0.4) as u8)
    } else {
        Color32::from_gray(v)
    }
}

/// egui's own greys (panels, text, weak text, buttons, separators) for the contrast; called at the
/// start and whenever the setting changes.
pub fn apply_contrast(ctx: &egui::Context, high: bool) {
    HIGH_CONTRAST.store(high, std::sync::atomic::Ordering::Relaxed);
    ctx.global_style_mut(|s| {
        let v = &mut s.visuals;
        let d = egui::Visuals::dark();
        let g = Color32::from_gray;
        // the darkest text (hints, counts, notes): egui's weak text is the text at 60 % (~84 on the
        // panel grey 18, 2.5 : 1); now 128 (4.7 : 1, WCAG AA for small text), high 170 (8 : 1)
        v.weak_text_color = Some(if high { g(170) } else { g(128) });
        v.panel_fill = if high { g(12) } else { g(18) };
        v.extreme_bg_color = if high { g(4) } else { g(8) };
        v.window_fill = if high { g(20) } else { d.window_fill };
        let w = &mut v.widgets;
        w.noninteractive.fg_stroke.color = if high { g(205) } else { d.widgets.noninteractive.fg_stroke.color };
        w.noninteractive.bg_stroke.color = if high { g(100) } else { d.widgets.noninteractive.bg_stroke.color };
        w.inactive.fg_stroke.color = if high { g(240) } else { d.widgets.inactive.fg_stroke.color };
        w.inactive.weak_bg_fill = if high { g(62) } else { d.widgets.inactive.weak_bg_fill };
        w.inactive.bg_fill = if high { g(74) } else { d.widgets.inactive.bg_fill };
        w.hovered.weak_bg_fill = if high { g(80) } else { d.widgets.hovered.weak_bg_fill };
        w.hovered.bg_fill = if high { g(88) } else { d.widgets.hovered.bg_fill };
        w.hovered.bg_stroke.color = if high { g(200) } else { d.widgets.hovered.bg_stroke.color };
        w.open.fg_stroke.color = if high { g(240) } else { d.widgets.open.fg_stroke.color };
        w.open.bg_stroke.color = if high { g(100) } else { d.widgets.open.bg_stroke.color };
    });
}

/// Minimum size of every button (= the R G B buttons).
pub const BTN: egui::Vec2 = vec2(30.0, 18.0);
/// Text size of buttons.
pub const BTN_TEXT: f32 = 12.0;
/// Corner radius of buttons, fields and checkboxes.
pub const BTN_RADIUS: u8 = 2;

/// Plain button, same size as the R G B buttons.
pub fn btn(ui: &mut Ui, text: &str) -> egui::Response {
    ui.add(egui::Button::new(egui::RichText::new(text).size(BTN_TEXT)).min_size(BTN))
}

/// Drag handle ("≡") of an effect row: button-sized grab area, hand cursor.
pub fn drag_handle(ui: &mut Ui) -> egui::Response {
    let (rect, r) = ui.allocate_exact_size(vec2(26.0, BTN.y), Sense::drag());
    if r.dragged() {
        ui.ctx().set_cursor_icon(egui::CursorIcon::Grabbing);
    } else if r.hovered() {
        ui.ctx().set_cursor_icon(egui::CursorIcon::Grab);
    }
    let v = ui.style().interact(&r);
    let p = ui.painter();
    p.rect_filled(rect, BTN_RADIUS as f32, v.weak_bg_fill);
    p.text(rect.center(), egui::Align2::CENTER_CENTER, "≡", egui::FontId::proportional(17.0), v.fg_stroke.color);
    r
}

/// Big checkbox (18x18): filled with `on_color` and a check mark when on.
/// Used for effects (active) and mixer layers (on).
pub fn check(ui: &mut Ui, on: &mut bool, on_color: Color32) -> egui::Response {
    let (rect, mut r) = ui.allocate_exact_size(vec2(BTN.y, BTN.y), Sense::click());
    if r.clicked() {
        *on = !*on;
        r.mark_changed();
    }
    let v = ui.style().interact(&r);
    let p = ui.painter();
    if *on {
        p.rect_filled(rect, BTN_RADIUS as f32, on_color);
        p.text(rect.center(), egui::Align2::CENTER_CENTER, "✔", egui::FontId::proportional(13.0), readable_on(on_color));
    } else {
        p.rect_filled(rect, BTN_RADIUS as f32, ui.visuals().widgets.inactive.weak_bg_fill);
    }
    p.rect_stroke(rect, BTN_RADIUS as f32, Stroke::new(1.0, v.fg_stroke.color.gamma_multiply(0.6)), StrokeKind::Inside);
    r
}

/// Black or white text, whichever reads better on `bg`.
pub fn readable_on(bg: Color32) -> Color32 {
    let l = 0.299 * bg.r() as f32 + 0.587 * bg.g() as f32 + 0.114 * bg.b() as f32;
    if l > 140.0 { Color32::BLACK } else { Color32::WHITE }
}

/// Button that is highlighted when `selected`.
pub fn choice(ui: &mut Ui, selected: bool, label: &str) -> egui::Response {
    let fill = if selected { ACCENT } else { ui.visuals().widgets.inactive.weak_bg_fill };
    let text_color = if selected { readable_on(ACCENT) } else { ui.visuals().text_color() };
    ui.add(egui::Button::new(egui::RichText::new(label).color(text_color).size(BTN_TEXT)).fill(fill).min_size(BTN))
}

/// All options as buttons in a row (wrapping onto more lines when needed), the active one in plum:
/// one click to any option, no dropdown. Returns the clicked option.
pub fn choice_row<T: PartialEq + Clone>(ui: &mut Ui, current: &T, options: &[(T, String, String)]) -> Option<T> {
    let mut clicked = None;
    ui.horizontal_wrapped(|ui| {
        ui.spacing_mut().item_spacing = egui::vec2(2.0, 2.0);
        for (v, label, tip) in options {
            let r = choice(ui, v == current, label);
            let r = if tip.is_empty() { r } else { r.on_hover_text(tip) };
            if r.clicked() {
                clicked = Some(v.clone());
            }
        }
    });
    clicked
}

pub fn layer_color(i: usize) -> Color32 {
    let c = crate::state::LAYER_COLORS[i % crate::state::NUM_LAYERS];
    Color32::from_rgb(c[0], c[1], c[2])
}

// ------------------------------------------------------------ bracket handles
// Shared by the clip timeline and the parameter range sliders: "[" at the start, "]" at the
// end of a limited part. What is grabbed is decided at the press position (not at "drag
// started", when the pointer has already moved), and the grab offset is kept.

/// Width of the grab handles.
const HANDLE_W: f32 = 9.0;
/// Height of timelines and range sliders.
pub const BAR_H: f32 = 22.0;

/// Grabbed part of a bar: 0 = body (scrub / set value), 1 = start "[", 2 = end "]".
#[derive(Clone, Copy)]
struct Grab {
    what: u8,
    offset: f32,
}

struct Brackets {
    start: Rect,
    end: Rect,
    over_start: bool,
    over_end: bool,
}

impl Brackets {
    fn new(outer: Rect, x_start: f32, x_end: f32, hover: Option<egui::Pos2>) -> Brackets {
        let start = Rect::from_min_max(pos2(x_start - 2.0, outer.top()), pos2(x_start + HANDLE_W, outer.bottom()));
        let end = Rect::from_min_max(pos2(x_end - HANDLE_W, outer.top()), pos2(x_end + 2.0, outer.bottom()));
        let mut b = Brackets { start, end, over_start: false, over_end: false };
        if let Some(p) = hover {
            b.over_start = b.hit(b.start, p);
            b.over_end = b.hit(b.end, p);
        }
        b
    }
    fn hit(&self, r: Rect, p: egui::Pos2) -> bool {
        r.expand2(vec2(4.0, 0.0)).contains(p)
    }
    /// what is under `p` (both handles: the nearer one wins)
    fn pick(&self, p: egui::Pos2, x_start: f32, x_end: f32) -> Grab {
        let mid = (x_start + x_end) * 0.5;
        if self.hit(self.start, p) && (!self.hit(self.end, p) || p.x < mid) {
            Grab { what: 1, offset: x_start - p.x }
        } else if self.hit(self.end, p) {
            Grab { what: 2, offset: x_end - p.x }
        } else {
            Grab { what: 0, offset: 0.0 }
        }
    }
    fn paint(&self, p: &egui::Painter) {
        for (r, active, left) in [(self.start, self.over_start, true), (self.end, self.over_end, false)] {
            let c = if active { Color32::WHITE } else { ACCENT };
            let bar = if left {
                Rect::from_min_max(pos2(r.left() + 2.0, r.top()), pos2(r.left() + 5.0, r.bottom()))
            } else {
                Rect::from_min_max(pos2(r.right() - 5.0, r.top()), pos2(r.right() - 2.0, r.bottom()))
            };
            p.rect_filled(bar, 1.0, c);
            let (x0, x1) = if left { (bar.left(), r.right()) } else { (r.left(), bar.right()) };
            p.rect_filled(Rect::from_min_max(pos2(x0, r.top()), pos2(x1, r.top() + 3.0)), 1.0, c);
            p.rect_filled(Rect::from_min_max(pos2(x0, r.bottom() - 3.0), pos2(x1, r.bottom())), 1.0, c);
        }
    }
}

/// Press-time grab handling. Returns the active grab while the button is down on `resp`.
fn track_grab(ui: &Ui, resp: &egui::Response, b: &Brackets, x_start: f32, x_end: f32) -> Option<Grab> {
    let id = resp.id.with("grab");
    // left button only (the right button resets a parameter, it must not move the value)
    let down = resp.is_pointer_button_down_on() && ui.input(|i| i.pointer.primary_down());
    let mut g: Option<(u8, f32)> = ui.data(|d| d.get_temp(id));
    if down && g.is_none() {
        if let Some(o) = ui.input(|i| i.pointer.press_origin()).or(resp.interact_pointer_pos()) {
            let pick = b.pick(o, x_start, x_end);
            g = Some((pick.what, pick.offset));
            ui.data_mut(|d| d.insert_temp(id, (pick.what, pick.offset)));
        }
    }
    if !down {
        ui.data_mut(|d| d.remove::<(u8, f32)>(id));
    }
    if b.over_start || b.over_end || g.is_some_and(|g| g.0 != 0) {
        ui.ctx().set_cursor_icon(egui::CursorIcon::ResizeHorizontal);
    }
    g.map(|(what, offset)| Grab { what, offset })
}

/// Range slider of an animated parameter: "[" "]" limiter handles (the animation range) and the
/// current value (white). In pause mode a click / drag on the bar sets the value.
pub fn range_slider(ui: &mut Ui, a: &mut AnimParam, min: f32, max: f32, integer: bool) -> egui::Response {
    range_slider_styled(ui, a, min, max, integer, None, false)
}

/// The range slider with a look of its own and the same behavior: `fill` paints the part from the
/// range start to the value in that color (a layer's mix in its layer color), `percent` shows the
/// value as "72 %".
pub fn range_slider_styled(ui: &mut Ui, a: &mut AnimParam, min: f32, max: f32, integer: bool, fill: Option<Color32>, percent: bool) -> egui::Response {
    slider_impl(ui, a, min, max, integer, fill, percent, true)
}

/// A plain value slider in the same look: no range brackets (nothing to animate, e.g. a crop).
pub fn value_slider(ui: &mut Ui, v: &mut f32, min: f32, max: f32, percent: bool) -> egui::Response {
    let mut a = AnimParam::new(*v, min, max);
    let r = slider_impl(ui, &mut a, min, max, false, None, percent, false);
    if r.changed() {
        *v = a.value.clamp(min.min(max), max.max(min));
    }
    r
}

#[allow(clippy::too_many_arguments)]
fn slider_impl(ui: &mut Ui, a: &mut AnimParam, min: f32, max: f32, integer: bool, fill: Option<Color32>, percent: bool, brackets: bool) -> egui::Response {
    let (outer, mut resp) = ui.allocate_exact_size(vec2(ui.available_width().max(60.0), BAR_H), Sense::click_and_drag());
    resp.widget_info(|| egui::WidgetInfo::slider(true, a.value as f64, "slider"));
    let rect = outer.shrink2(vec2(2.0, 0.0));
    let span = (max - min).abs().max(1e-6);
    let to_x = |v: f32| rect.left() + ((v - min) / span).clamp(0.0, 1.0) * rect.width();
    let to_v = |x: f32| {
        let v = min + ((x - rect.left()) / rect.width()).clamp(0.0, 1.0) * span;
        if integer { v.round() } else { v }
    };
    if a.lo > a.hi {
        std::mem::swap(&mut a.lo, &mut a.hi);
    }
    let (xs, xe) = (to_x(a.lo), to_x(a.hi));
    let b = Brackets::new(outer, xs, xe, resp.hover_pos());
    let grab = if brackets {
        track_grab(ui, &resp, &b, xs, xe)
    } else if resp.is_pointer_button_down_on() && ui.input(|i| i.pointer.primary_down()) {
        Some(Grab { what: 0, offset: 0.0 })
    } else {
        None
    };
    if let (Some(g), Some(pp)) = (grab.or(if resp.clicked() { Some(Grab { what: 0, offset: 0.0 }) } else { None }), resp.interact_pointer_pos()) {
        let v = to_v(pp.x + g.offset);
        match g.what {
            1 => a.lo = v.min(a.hi),
            2 => a.hi = v.max(a.lo),
            _ if a.mode == PlayMode::Pause => {
                a.value = v;
                // keep the animation phase in sync with a hand-set value
                let r = a.hi - a.lo;
                if r.abs() > 1e-6 {
                    a.phase = ((v - a.lo) / r).clamp(0.0, 1.0);
                }
            }
            _ => {}
        }
        resp.mark_changed();
    }
    let p = ui.painter();
    let track = rect.shrink2(vec2(0.0, 3.0));
    p.rect_filled(track, 2.0, ui.visuals().extreme_bg_color);
    p.rect_filled(Rect::from_min_max(pos2(xs, track.top()), pos2(xe, track.bottom())), 0.0, gray(62));
    let vx = to_x(a.value);
    if let Some(c) = fill {
        p.rect_filled(Rect::from_min_max(pos2(xs, track.top()), pos2(vx.max(xs), track.bottom())), 0.0, c);
    }
    if brackets {
        b.paint(p);
    }
    p.line_segment([pos2(vx, track.top()), pos2(vx, track.bottom())], Stroke::new(2.0, Color32::WHITE));
    let txt = if percent {
        format!("{:.0} %", a.value * 100.0)
    } else if integer {
        format!("{:.0}", a.value)
    } else {
        format!("{:.2}", a.value)
    };
    // the text sits at the right end: on the fill it takes the color readable on it
    let at = rect.right_center() - vec2(HANDLE_W + 6.0, 0.0);
    let color = match fill {
        Some(c) if vx > at.x - 30.0 => readable_on(c),
        _ => ui.visuals().weak_text_color(),
    };
    p.text(at, egui::Align2::RIGHT_CENTER, txt, egui::FontId::monospace(10.0), color);
    resp
}

/// Play mode, loop mode, speed (free/bpm) and ½x/2x in one compact row.
/// Gap between the button groups of a transport row (play directions | loop modes | speed).
const GROUP_GAP: f32 = 10.0;

pub fn transport_row(ui: &mut Ui, mode: &mut PlayMode, loop_mode: &mut LoopMode, speed: &mut Speed, free_label: &str) {
    ui.horizontal_wrapped(|ui| {
        ui.spacing_mut().item_spacing.x = 2.0;
        for m in PlayMode::ALL {
            if choice(ui, *mode == m, m.icon()).on_hover_text(m.label()).clicked() {
                *mode = m;
            }
        }
        ui.add_space(GROUP_GAP);
        for l in LoopMode::ALL {
            if choice(ui, *loop_mode == l, l.label()).clicked() {
                *loop_mode = l;
            }
        }
        ui.add_space(GROUP_GAP);
        speed_widget(ui, speed, free_label, *mode == PlayMode::Jumpcut);
    });
}

/// `jumpcut`: the play mode is jumpcut; without bpm it then sets the jumps per second (a clip
/// keeps its playback rate too: it plays between the jumps; "x" is a clip's free label).
pub fn speed_widget(ui: &mut Ui, speed: &mut Speed, free_label: &str, jumpcut: bool) {
    if choice(ui, speed.bpm_mode, "bpm").on_hover_text("speed follows the global bpm (beats per part / cycle; also the jumpcut interval)\noff: free, and a jumpcut jumps so many times per second").clicked() {
        speed.bpm_mode = !speed.bpm_mode;
    }
    if speed.bpm_mode {
        ui.add(egui::DragValue::new(&mut speed.beats).range(0.25..=64.0).speed(0.05).suffix(" beats"));
    } else if jumpcut {
        if free_label == "x" {
            ui.add(egui::DragValue::new(&mut speed.free).range(0.01..=16.0).speed(0.01).suffix(free_label)).on_hover_text("playback rate between the jumps");
        }
        ui.add(egui::DragValue::new(&mut speed.jump_hz).range(crate::state::JUMP_HZ.0..=crate::state::JUMP_HZ.1).speed(0.02).max_decimals(2).suffix(" jumps/s"))
            .on_hover_text("how often it jumps, independent of the bpm");
    } else {
        ui.add(egui::DragValue::new(&mut speed.free).range(0.01..=16.0).speed(0.01).suffix(free_label));
    }
    if btn(ui, "½x").clicked() {
        speed.half(jumpcut);
    }
    if btn(ui, "2x").clicked() {
        speed.double(jumpcut);
    }
}

/// Timeline with limiters and position marker. Returns Some(norm) if the user scrubbed.
/// The limiters are the same bracket handles ([ ]) as on the range sliders.
pub fn timeline(ui: &mut Ui, t: &mut ClipTransport, position: f64, duration: Option<f64>) -> Option<f32> {
    let (outer, resp) = ui.allocate_exact_size(vec2(ui.available_width().max(60.0), BAR_H), Sense::click_and_drag());
    let rect = outer.shrink2(vec2(2.0, 0.0));
    let to_x = |n: f32| rect.left() + n.clamp(0.0, 1.0) * rect.width();
    let to_n = |x: f32| ((x - rect.left()) / rect.width()).clamp(0.0, 1.0);
    let (xs, xe) = (to_x(t.in_pt), to_x(t.out_pt));
    let b = Brackets::new(outer, xs, xe, resp.hover_pos());
    let grab = track_grab(ui, &resp, &b, xs, xe);
    let mut scrub = None;
    if let (Some(g), Some(pp)) = (grab, resp.interact_pointer_pos()) {
        match g.what {
            1 => t.in_pt = to_n(pp.x + g.offset).min(t.out_pt - 0.01),
            2 => t.out_pt = to_n(pp.x + g.offset).max(t.in_pt + 0.01),
            _ => {
                if resp.dragged() || resp.clicked() {
                    scrub = Some(to_n(pp.x));
                }
            }
        }
    } else if resp.clicked() {
        if let Some(pp) = resp.interact_pointer_pos() {
            if b.pick(pp, xs, xe).what == 0 {
                scrub = Some(to_n(pp.x));
            }
        }
    }
    let p = ui.painter();
    let track = rect.shrink2(vec2(0.0, 3.0));
    p.rect_filled(track, 2.0, ui.visuals().extreme_bg_color);
    // limited part: neutral grey (colors are reserved for the layer color-code)
    p.rect_filled(Rect::from_min_max(pos2(xs, track.top()), pos2(xe, track.bottom())), 0.0, gray(62));
    b.paint(p);
    if let Some(d) = duration {
        let x = to_x((position / d.max(1e-3)) as f32);
        p.line_segment([pos2(x, track.top()), pos2(x, track.bottom())], Stroke::new(2.0, Color32::WHITE));
        p.text(
            rect.right_center() - vec2(HANDLE_W + 6.0, 0.0),
            egui::Align2::RIGHT_CENTER,
            format!("{:.1}/{:.1}s", position, d),
            egui::FontId::monospace(10.0),
            ui.visuals().weak_text_color(),
        );
    } else {
        p.text(rect.center(), egui::Align2::CENTER_CENTER, "loading…", egui::FontId::monospace(10.0), ui.visuals().weak_text_color());
    }
    scrub
}

/// One cell of the mix button grid (all cells same size, accent when on).
fn cell(ui: &mut Ui, on: bool, text: &str) -> egui::Response {
    let fill = if on { ACCENT } else { ui.visuals().widgets.inactive.weak_bg_fill };
    let color = if on { readable_on(ACCENT) } else { ui.visuals().text_color() };
    ui.add_sized(BTN, egui::Button::new(egui::RichText::new(text).color(color).size(BTN_TEXT)).fill(fill))
}

/// Right margin of the "Ch R G B" group, keeps it away from the × of effect rows / layers.
const MIX_RIGHT_MARGIN: f32 = 28.0;

/// The mix controls of a mixer layer: mix type, R G B, and the mix as a parameter slider (range
/// limits, play modes, loop, speed). The value goes into mix.amount at once.
pub fn layer_mix_controls(ui: &mut Ui, layer: &mut crate::state::Layer, color: Color32, id_salt: impl std::hash::Hash + std::fmt::Debug) {
    anim_mix_controls(ui, &mut layer.mix, &mut layer.mix_anim, color, "how strongly this layer covers what is below it", None, id_salt);
}

/// The mix controls of an effect: as a layer's, the fill in plum (the layer colors stand for layers).
/// `star`: the mix slider is a favorite (Some(true)) or can be starred (Some(false)); returns a
/// click on the star.
pub fn effect_mix_controls(ui: &mut Ui, fx: &mut crate::state::EffectInst, star: Option<bool>, id_salt: impl std::hash::Hash + std::fmt::Debug) -> bool {
    anim_mix_controls(ui, &mut fx.mix, &mut fx.mix_anim, ACCENT, "how much of the effect is mixed over what goes into it", star, id_salt)
}

/// Mix type, R G B, and the mix as a parameter slider (range limits, play modes, loop, speed),
/// filled in `color`, in percent. The value goes into mix.amount at once.
fn anim_mix_controls(ui: &mut Ui, mix: &mut Mix, anim: &mut Option<AnimParam>, color: Color32, plain_tip: &str, star: Option<bool>, id_salt: impl std::hash::Hash + std::fmt::Debug) -> bool {
    let mut starred = false;
    ui.push_id(id_salt, |ui| {
        let tip = match mix.mix_type {
            crate::state::MixType::LumaKey => "luma fade: lower = more of the dark parts disappear (100 % = only black is keyed out, 0 % = nothing left)",
            crate::state::MixType::InvLumaKey => "luma fade: lower = more of the bright parts disappear (100 % = only white is keyed out, 0 % = nothing left)",
            _ => plain_tip,
        };
        // mix type and R G B as for effects, without their percent slider
        let gap = 2.0;
        let mix_w = 4.0 * (BTN.x + gap);
        let ch_w = 22.0 + 3.0 * (BTN.x + gap) + MIX_RIGHT_MARGIN;
        let one_line = ui.available_width() >= mix_w + ch_w + 12.0;
        let ch_group = |ui: &mut Ui, mix: &mut Mix| {
            ui.with_layout(egui::Layout::right_to_left(egui::Align::Center), |ui| {
                ui.spacing_mut().item_spacing = vec2(gap, gap);
                ui.add_space(MIX_RIGHT_MARGIN);
                for i in (0..3).rev() {
                    if cell(ui, mix.rgb[i], ["R", "G", "B"][i]).on_hover_text("channel on/off").clicked() {
                        mix.rgb[i] = !mix.rgb[i];
                    }
                }
                ui.add_space(2.0);
                ui.label(egui::RichText::new("Ch").weak());
            });
        };
        ui.horizontal(|ui| {
            ui.spacing_mut().item_spacing = vec2(gap, gap);
            for m in MixType::ALL {
                if cell(ui, mix.mix_type == m, m.short()).on_hover_text(m.label()).clicked() {
                    mix.mix_type = m;
                }
            }
            if one_line {
                ch_group(ui, mix);
            }
        });
        if !one_line {
            ui.horizontal(|ui| ch_group(ui, mix));
        }
        // the mix: a parameter slider with its transport row, filled in `color`, in percent
        let a = crate::state::mix_anim(mix, anim);
        ui.horizontal(|ui| {
            ui.spacing_mut().item_spacing.x = 2.0;
            // the favorite star, as at a parameter: ★ always, ☆ while the slider or star is hovered
            let star_r = star.map(|on| {
                let (r, resp) = ui.allocate_exact_size(vec2(STAR_W, BAR_H), Sense::click());
                (on, r, resp)
            });
            let s = range_slider_styled(ui, a, 0.0, 1.0, false, Some(color), true).on_hover_text(tip);
            // an effect's mix: a right click puts it back to its default, always 100 % (as a parameter's
            // right click; on press, like there)
            if star.is_some() && ui.input(|i| i.pointer.button_pressed(egui::PointerButton::Secondary)) && ui.rect_contains_pointer(s.rect) {
                *a = AnimParam::new(1.0, 0.0, 1.0);
            }
            if let Some((on, r, resp)) = star_r {
                if on || resp.hovered() || s.hovered() {
                    let c = if on { ACCENT } else if resp.hovered() { gray(200) } else { gray(90) };
                    ui.painter().text(r.center(), egui::Align2::CENTER_CENTER, if on { "★" } else { "☆" }, egui::FontId::proportional(13.0), c);
                }
                starred = resp.on_hover_text(if on { "remove the mix from the favorites" } else { "favorite: the mix joins the favorites (/fav on a controller)" }).clicked();
            }
        });
        transport_row(ui, &mut a.mode, &mut a.loop_mode, &mut a.speed, "/s");
        let v = a.value.clamp(0.0, 1.0);
        mix.amount = v;
    });
    starred
}

/// Width of a favorite star in front of a name or slider.
pub const STAR_W: f32 = 14.0;

/// Paint a GL texture (bottom-up) into `rect`, keeping aspect `aspect` (letterbox).
pub fn paint_tex(ui: &Ui, rect: Rect, tex: Option<egui::TextureId>, aspect: f32) {
    let p = ui.painter_at(rect);
    p.rect_filled(rect, 0.0, Color32::BLACK);
    if let Some(id) = tex {
        let r = fit(rect, aspect);
        p.image(id, r, Rect::from_min_max(pos2(0.0, 1.0), pos2(1.0, 0.0)), Color32::WHITE);
    }
}

pub fn fit(rect: Rect, aspect: f32) -> Rect {
    let ra = rect.width() / rect.height().max(1.0);
    let size = if ra > aspect { vec2(rect.height() * aspect, rect.height()) } else { vec2(rect.width(), rect.width() / aspect) };
    Rect::from_center_size(rect.center(), size)
}

/// Rectangle frame around a rect.
pub fn outline(ui: &Ui, rect: Rect, width: f32, color: Color32) {
    ui.painter().rect_stroke(rect, 2.0, Stroke::new(width, color), StrokeKind::Inside);
}

/// Size of the resource meter (3 bars).
pub const METER_SIZE: Vec2 = vec2(13.0, 11.0);

/// Resource meter: 3 grey bars like a signal meter, `level` 1..3 of them lit
/// (grey only: colors are reserved for the layers).
pub fn paint_meter(p: &egui::Painter, rect: Rect, level: u8) {
    paint_meter_in(p, rect, level, gray(225), gray(75));
}

/// A shader's FOOTPRINT (light / medium / heavy, from its header): the meter's three bars, lit in
/// grey, as what to expect before it runs.
pub fn footprint(ui: &mut Ui, level: u8, tip: &str) -> egui::Response {
    let (rect, r) = ui.allocate_exact_size(METER_SIZE, Sense::hover());
    paint_meter_in(ui.painter(), rect, level, gray(175), gray(55));
    r.on_hover_text(tip)
}

fn paint_meter_in(p: &egui::Painter, rect: Rect, level: u8, lit: Color32, unlit: Color32) {
    let bw = 3.0;
    let gap = (rect.width() - 3.0 * bw) / 2.0;
    for i in 0..3u8 {
        let h = rect.height() * (0.45 + 0.275 * i as f32);
        let x = rect.left() + i as f32 * (bw + gap);
        let bar = Rect::from_min_max(pos2(x, rect.bottom() - h), pos2(x + bw, rect.bottom()));
        let c = if i < level { lit } else { unlit };
        p.rect_filled(bar, 0.0, c);
    }
}

/// Resource meter in a layout, tooltip with the numbers.
pub fn meter(ui: &mut Ui, level: u8, tip: &str) -> egui::Response {
    let (rect, r) = ui.allocate_exact_size(METER_SIZE, Sense::hover());
    paint_meter(ui.painter(), rect, level);
    r.on_hover_text(tip)
}

/// Width of the label column in the config groups.
pub const CONFIG_LABEL_W: f32 = 92.0;

/// A titled group in the settings (output options, general config): a thin frame, a small grey
/// title, then rows.
pub fn config_group(ui: &mut Ui, title: &str, add: impl FnOnce(&mut Ui)) {
    ui.add_space(4.0);
    egui::Frame::new()
        .stroke(ui.visuals().widgets.noninteractive.bg_stroke)
        .corner_radius(BTN_RADIUS)
        .inner_margin(egui::Margin::symmetric(8, 6))
        .show(ui, |ui| {
            ui.set_width(ui.available_width());
            ui.label(egui::RichText::new(title).weak().size(BTN_TEXT));
            ui.add_space(2.0);
            add(ui);
        });
}

/// One row of a config group: label in a fixed column (empty = continuation), then the controls.
pub fn config_row(ui: &mut Ui, label: &str, add: impl FnOnce(&mut Ui)) {
    ui.horizontal(|ui| {
        ui.allocate_ui_with_layout(vec2(CONFIG_LABEL_W, BTN.y), egui::Layout::left_to_right(egui::Align::Center), |ui| {
            ui.set_width(CONFIG_LABEL_W);
            if !label.is_empty() {
                ui.label(label);
            }
        });
        add(ui);
    });
}

/// An audio level: -60 .. 0 dB, the RMS as a dark grey fill, the peak as a light one, the dB of the
/// peak at the right end; red when it touched full scale within the last second (clipping).
pub fn level_bar(ui: &mut Ui, peak: f32, rms: f32, clipped: bool) -> egui::Response {
    let (outer, resp) = ui.allocate_exact_size(vec2(ui.available_width().max(60.0), BAR_H), Sense::hover());
    let track = outer.shrink2(vec2(2.0, 3.0));
    let to_x = |v: f32| {
        let db = crate::audio::to_db(v).max(-60.0);
        track.left() + (db + 60.0) / 60.0 * track.width()
    };
    let p = ui.painter();
    p.rect_filled(track, 2.0, ui.visuals().extreme_bg_color);
    let peak_c = if clipped { Color32::from_rgb(200, 40, 40) } else { gray(150) };
    p.rect_filled(Rect::from_min_max(track.min, pos2(to_x(peak), track.bottom())), 0.0, peak_c);
    p.rect_filled(Rect::from_min_max(track.min, pos2(to_x(rms), track.bottom())), 0.0, gray(95));
    let db = crate::audio::to_db(peak);
    let txt = if db <= -60.0 { "silent".to_string() } else { format!("{db:.0} dB") };
    p.text(outer.right_center() - vec2(6.0, 0.0), egui::Align2::RIGHT_CENTER, txt, egui::FontId::monospace(10.0), ui.visuals().text_color());
    resp.on_hover_text("level after the gain: peak (light), loudness / RMS (dark); red = it reaches full scale, turn the gain down")
}
