VAR player_name = "Player"
-> start
=== start ===
Alo , có phải anh là người muốn làm việc cho nhà hàng chúng tôi ? #speaker:Owner
Đúng. #speaker:Player
Hmm , được rồi vậy thì hãy cho tôi biết tên của anh được chứ #speaker:Owner
[[ASK_NAME]]
Được rồi xin chào {player_name}. Chào mừng đến với nhà hàng DINER , tôi không biết anh có thắc mắc gì về công việc sắp tới không ? #speaker:Owner
    + [Cần]
        -> explain
    + [Không]
        Hmm , vậy chúc anh may mắn.#speaker:Owner
        -> END
=== explain ===
Đây là phần giải thích gameplay , thêm vào sau 
-> END
