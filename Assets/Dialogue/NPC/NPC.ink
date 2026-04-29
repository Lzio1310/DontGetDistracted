VAR is_anomaly_customer = false
VAR anomaly_question_count = 0
VAR anomaly_reaction_stage = 0
VAR anomaly_attack_triggered = false
VAR anomaly_sign_food = false
VAR anomaly_sign_sound = false
VAR anomaly_sign_body = false
VAR anomaly_sign_entrance = false
VAR npc_order_summary = "món trong thực đơn"

-> start

=== start ===
{is_anomaly_customer:
    -> anomaly_intro
- else:
    -> normal_intro
}

=== normal_intro ===
Xin chào, anh là nhân viên mới sao?. #speaker:NPC
+ [Quý khách đặt món kỳ vậy?]
    [[ANOMALY_Q_WEIRD_FOOD]]
    Quý khách đặt món kỳ vậy? #speaker:Player
    -> normal_reaction

+ [Cơ thể quý khách bị gì sao?]
    [[ANOMALY_Q_BODY]]
    Cơ thể quý khách bị gì sao? #speaker:Player
    -> normal_reaction

+ [Quý khách có nghe thấy gì lạ không?]
    [[ANOMALY_Q_SOUND]]
    Quý khách có nghe thấy gì lạ không? #speaker:Player
    -> normal_reaction

+ [Quý khách cảm nhận được điều gì lạ không?]
    [[ANOMALY_Q_FEELING]]
    Quý khách cảm nhận được điều gì lạ không? #speaker:Player
    -> normal_reaction

=== normal_reaction ===
{anomaly_reaction_stage:
- 1:
    ...Không? Bạn hỏi gì kỳ vậy? #speaker:NPC
- 2:
    Tôi bắt đầu thấy không thoải mái rồi đấy... #speaker:NPC
- else:
    Thôi đủ rồi. Tôi đi đây! #speaker:NPC
}
-> END

// ================= ANOMALY =================

=== anomaly_intro ===
... #speaker:NPC

+ [Quý khách đặt món kỳ vậy?]
    [[ANOMALY_Q_WEIRD_FOOD]]
    Quý khách đặt món kỳ vậy? #speaker:Player
    -> anomaly_response

+ [Cơ thể quý khách bị gì sao?]
    [[ANOMALY_Q_BODY]]
    Cơ thể quý khách bị gì sao? #speaker:Player
    -> anomaly_response

+ [Quý khách có nghe thấy gì lạ không?]
    [[ANOMALY_Q_SOUND]]
    Quý khách có nghe thấy gì lạ không? #speaker:Player
    -> anomaly_response

+ [Quý khách cảm nhận được điều gì lạ không?]
    [[ANOMALY_Q_FEELING]]
    Quý khách cảm nhận được điều gì lạ không? #speaker:Player
    -> anomaly_response

=== anomaly_response ===
{anomaly_reaction_stage:
- 1:
    {
    - anomaly_sign_food:
        ...Món ăn của tôi hoàn toàn bình thường. #speaker:NPC
    - anomaly_sign_body:
        Cơ thể tôi vẫn ổn. #speaker:NPC
    - anomaly_sign_sound:
        Bạn nghe nhầm thôi. #speaker:NPC
    - anomaly_sign_entrance:
        Không có gì xảy ra ở cả?. #speaker:NPC
    - else:
        ...Bạn đang nói gì vậy? #speaker:NPC
    }
- 2:
    Anh hơi phiền rồi đấy ... #speaker:NPC
- else:
    ... #speaker:NPC
    NGƯƠI KHÔNG NÊN BIẾT ĐIỀU ĐÓ. #speaker:NPC Anomaly
    [[ANOMALY_ATTACK_TRIGGER]]
}
-> END
