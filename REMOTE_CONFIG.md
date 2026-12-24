# Remote Config keys

Every value the game reads from Firebase Remote Config. Generated from
`Assets/script/Scripts/Config/RemoteConfigKeys.cs`, the one place keys are defined.

- **Default** is what the game uses when the key is missing from the console, or when there's no internet.
  Every default equals how the game plays today.
- **Allowed** is the range the game accepts. A value outside it is ignored and the default kept.
- In the console, add the key exactly as written, of type Number or Boolean (ad IDs are String), then **Publish**.
- New values are fetched when the game starts and take effect from the next game, never in the middle of one.
- Board size applies to both Classic and Pirate mode (not Adventure). Layout and drag values apply to every mode.
- `ba_*` keys are Pirate mode only; `score_per_*`, `classic_combo_*` and `classic_board_clear_bonus` keys are the plain Classic only.


## Ads

| Key | Default | Allowed | Notes |
|---|---|---|---|
| `ads_enabled` | true |  |  |
| `ads_interstitial_unit_id_android` | Google test ID |  |  |
| `ads_rewarded_unit_id_android` | Google test ID |  |  |
| `ads_interstitial_unit_id_ios` | Google test ID |  |  |
| `ads_rewarded_unit_id_ios` | Google test ID |  |  |
| `ads_interstitial_cooldown_seconds` | 0 | 0 – 3600 |  |
| `ads_interstitial_min_level_ends` | 0 | 0 – 100 |  |

## Adventure difficulty curves

| Key | Default | Allowed | Notes |
|---|---|---|---|
| `adv_difficulty_ceiling` | 75 | 0 – 100 |  |
| `adv_difficulty_saturation_level` | 65 | 1 – 1000 |  |
| `adv_in_level_difficulty_peak` | 90 | 0 – 100 |  |
| `adv_size_saturation_level` | 150 | 1 – 1000 |  |
| `adv_target_floor` | 12 | 1 – 500 |  |
| `adv_target_ceiling` | 45 | 1 – 500 |  |
| `adv_fill_floor` | 8 | 0 – 64 |  |
| `adv_fill_ceiling` | 18 | 0 – 64 |  |
| `adv_min_per_type` | 3 | 0 – 50 |  |
| `adv_first_generated_level` | 4 | 1 – 1000 |  |

## Tray selection

| Key | Default | Allowed | Notes |
|---|---|---|---|
| `tray_jackpot_relief_fill` | 0.45 | 0 – 1 |  |
| `tray_min_safe_anchors` | 3 | 0 – 64 |  |
| `tray_robust_anchor_cap` | 12 | 0 – 64 |  |

## Gifts

| Key | Default | Allowed | Notes |
|---|---|---|---|
| `gift_enabled` | true |  |  |
| `gift_cooldown_refills_classic` | 3 | 0 – 100 |  |
| `gift_adventure_scale` | 0.35 | 0 – 1 |  |
| `gift_adventure_cooldown_refills` | 6 | 0 – 100 |  |

## Classic difficulty and scoring

| Key | Default | Allowed | Notes |
|---|---|---|---|
| `classic_score_for_max_difficulty` | 500000 | 1 – 100000000 |  |
| `classic_random_initial_shapes` | 2 | 0 – 10 |  |
| `score_per_placed_cell` | 10 | 0 – 10000 |  |
| `score_per_cleared_cell` | 100 | 0 – 10000 |  |
| `classic_combo_step` | 0.1 | 0 – 5 | added to a clear's multiplier for each clearing move in a row (0.1 = 10%) |
| `classic_combo_max_steps` | 10 | 0 – 100 | most combo steps that count |
| `classic_board_clear_bonus` | 4000 | 0 – 1000000 | points for emptying the whole board |

## Revive and economy

| Key | Default | Allowed | Notes |
|---|---|---|---|
| `revive_max_per_run` | 3 | 0 – 20 |  |
| `revive_countdown_seconds` | 5 | 1 – 60 |  |
| `no_moves_revive_delay` | 5 | 0 – 60 |  |
| `daily_bonus_enabled` | true |  |  |
| `daily_bonus_min_levels` | 1 | 0 – 50 |  |
| `daily_bonus_max_levels` | 3 | 0 – 50 |  |

## Operations

| Key | Default | Allowed | Notes |
|---|---|---|---|
| `debug_log_shape_selection` | false |  |  |
| `debug_log_grid_placer` | false |  |  |

## Board and drag

| Key | Default | Allowed | Notes |
|---|---|---|---|
| `classic_board_width` | 8 | 5 – 12 | columns on the Classic board |
| `classic_board_height` | 8 | 5 – 12 | rows on the Classic board |
| `layout_board_width` | 0.94 | 0 – 1 | share of the screen width the board fills (0 = old fit) |
| `layout_board_top` | 92 | 20 – 300 | board top, in game px from the top of a 195x422 screen |
| `drag_lift_min` | 1 | 0 – 5 | world units the piece sits above the finger at first |
| `drag_lift_max` | 1 | 0 – 8 | ...and at most, after dragging up |
| `drag_lift_range_pixels` | 600 | 1 – 5000 | screen px of upward drag to reach the max lift |
| `drag_side_max` | 0 | 0 – 5 | extra sideways lead, in world units |
| `drag_side_range_pixels` | 600 | 1 – 5000 | screen px of sideways drag to reach it |
| `drag_tray_scale` | 0.65 | 0.1 – 2 | piece size in the tray (1 = board size) |
| `drag_held_scale` | 1 | 0.1 – 2 | piece size while held |
| `drag_pick_up_seconds` | 0.15 | 0 – 2 | grow / shrink time when picked up or let go |
| `drag_return_seconds` | 0.18 | 0 – 2 | time to slide back to the tray after a bad drop (0 = jump back) |
| `drag_settle_seconds` | 0.09 | 0 – 1 | time for a dropped piece to slide the last bit into its cells (0 = jump there) |
| `mobile_frame_rate` | 60 | 30 – 120 | frames per second on phones (Unity's own default there is 30) |
| `drag_follow_gain` | 1.3 | 0.5 – 3 | piece travel per px of finger travel (1 = glued to the finger, 1.3 = a little ahead of it) |
| `drag_start_pixels` | 3 | 0 – 50 | finger travel before a drag starts (lower = the piece reacts sooner) |

## Block Armada rules (Classic)

| Key | Default | Allowed | Notes |
|---|---|---|---|
| `ba_clock_seconds` | 60 | 5 – 600 | the clock's full time, in seconds |
| `ba_wave_seconds` | 30 | 5 – 600 | seconds of play per wave |
| `ba_max_wave` | 5 | 0 – 20 | 0-based: 5 means waves 1 to 6 |
| `ba_drain_per_wave` | 0.15 | 0 – 2 | each wave the clock runs this much faster (0.15 = 15%) |
| `ba_seconds_per_line` | 3 | 0 – 60 | seconds added for each cleared line |
| `ba_board_clear_seconds` | 5 | 0 – 120 | seconds added for clearing the whole board |
| `ba_hourglass_seconds` | 10 | 0 – 120 | seconds the hourglass adds |
| `ba_points_per_placed_cell` | 1 | 0 – 1000 | points per block placed |
| `ba_line_base` | 10 | 0 – 10000 | points for a line (times lines squared: 2 lines at once = 4x) |
| `ba_streak_step` | 0.5 | 0 – 10 | streak multiplier gained per streak step |
| `ba_max_streak_steps` | 5 | 0 – 50 | most streak steps that count |
| `ba_points_per_extra_cell` | 3 | 0 – 1000 | points per block a special clears beyond the lines |
| `ba_board_clear_bonus` | 50 | 0 – 100000 | bonus for clearing the whole board |
| `ba_first_pirate_at` | 45 | 0 – 3600 | seconds of play before the first pirate shot |
| `ba_pirate_gap_min` | 24 | 1 – 600 | seconds between pirate shots: at least this... |
| `ba_pirate_gap_random` | 10 | 0 – 600 | ...plus up to this much at random |
| `ba_first_shark_at` | 80 | 0 – 3600 | seconds of play before the first shark |
| `ba_shark_gap_min` | 45 | 1 – 600 | seconds between sharks: at least this... |
| `ba_shark_gap_random` | 15 | 0 – 600 | ...plus up to this much at random |
| `ba_shark_retry` | 5 | 0.5 – 120 | no room for a shark: seconds before it tries again |
| `ba_wave_speed_up` | 0.08 | 0 – 0.12 | each wave shortens enemy gaps by this fraction |
| `ba_shot_fires_after` | 1.5 | 0.1 – 10 | seconds from the warning to the shot |
| `ba_shot_lands_after` | 2.15 | 0.1 – 10 | seconds from the warning to the hit (more than fires-after) |
| `ba_chain_min_gems` | 8 | 0 – 64 | blocks on the board needed for a chain shot |
| `ba_chain_chance` | 0.4 | 0 – 1 | chance a shot is chains rather than a cannonball (0-1) |
| `ba_shark_min_gems` | 4 | 0 – 64 | blocks on the board needed for a shark |
| `ba_blocked_points` | 20 | 0 – 10000 | points for each shot the player blocks |
| `ba_bite_seconds` | 10 | 0 – 120 | seconds a shark bite takes off the clock |
| `ba_force_chest_tray` | 7 | 1 – 100 | trays without a chest before one is forced |
| `ba_first_special_tray` | 3 | 0 – 100 | first tray that can hold special tiles |
| `ba_special_chance` | 0.25 | 0 – 1 | chance a tray gets a special tile (0-1) |
| `ba_orca_first_letter_tray` | 6 | 0 – 100 | first tray that can hold an A letter |
| `ba_orca_force_letter_tray` | 10 | 1 – 100 | trays without a letter before one is forced |
| `ba_orca_letter_chance` | 0.15 | 0 – 1 | chance a tray gets an A letter (0-1) |
| `ba_orca_points_per_block` | 20 | 0 – 10000 | points per block the orca eats |
| `ba_orca_strike_bonus` | 100 | 0 – 100000 | bonus for an orca strike |
| `ba_alert_seconds` | 2.1 | 0.3 – 10 | how long an alert banner stays |
| `ba_close_call_seconds` | 6 | 0 – 60 | clock seconds left that count as a close call |
| `ba_tutorial_min_show` | 1.2 | 0 – 5 | seconds after a tutorial card appears before a tap can close it |
| `ba_new_per_game` | 2 | 1 – 20 | most tiles and enemies a player meets for the first time in one game |
| `ba_new_gap_seconds` | 40 | 0 – 600 | seconds of play between one new thing and the next |
| `ba_kinds_per_game` | 4 | 1 – 7 | most kinds of power-ups in one game (there are 7) |
| `ba_demo_min_show` | 2 | 0 – 6 | seconds a finger demonstration stays before a tap can close it |
