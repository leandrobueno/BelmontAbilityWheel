using T = System.Collections.Generic.Dictionary<string, string>;

namespace AbilityWheel;

// Slot rows ({0}: the slot number, 1-8) and the wheels on one button. Since 1.9.0 a slot takes a
// card or a weapon, so these no longer speak of spell slots and weapon slots.
internal static partial class Texts
{
    internal static readonly T SlotKey = new()
    {
        ["en"] = "Keyboard key for slot {0}", ["fr"] = "Touche clavier de l'emplacement {0}",
        ["de"] = "Tastaturtaste für Platz {0}", ["es"] = "Tecla de la casilla {0}",
        ["it"] = "Tasto tastiera dello slot {0}", ["pt-BR"] = "Tecla do espaço {0}",
        ["ru"] = "Клавиша ячейки {0}", ["ja"] = "スロット{0}のキー", ["ko"] = "슬롯 {0} 키보드 키",
        ["zh-CN"] = "位置 {0} 的键盘按键", ["zh-TW"] = "位置 {0} 的鍵盤按鍵",
    };

    internal static readonly T SlotKeyHint = new()
    {
        ["en"] = "Uses that slot at once: casts its card or switches to its weapon. No hold needed on keyboard.",
        ["fr"] = "Utilise aussitôt cet emplacement : lance sa carte ou prend son arme. Pas besoin de maintenir au clavier.",
        ["de"] = "Benutzt diesen Platz sofort: wirkt seine Karte oder wechselt zu seiner Waffe. Auf der Tastatur ohne Halten.",
        ["es"] = "Usa esa casilla al instante: lanza su carta o cambia a su arma. Con teclado no hace falta mantener nada.",
        ["it"] = "Usa subito quello slot: lancia la sua carta o passa alla sua arma. Con la tastiera non serve tenere premuto nulla.",
        ["pt-BR"] = "Usa esse espaço na hora: lança a carta ou troca para a arma dele. No teclado não é preciso segurar nada.",
        ["ru"] = "Сразу использует эту ячейку: применяет её карту или берёт её оружие. На клавиатуре ничего удерживать не нужно.",
        ["ja"] = "そのスロットをすぐに使います：カードなら使用し、武器なら切り替えます。キーボードでは長押し不要です。",
        ["ko"] = "해당 슬롯을 바로 사용합니다: 카드는 사용하고 무기는 전환합니다. 키보드에서는 누르고 있을 필요가 없습니다.",
        ["zh-CN"] = "按下即使用该位置:施放其中的卡牌或切换为其中的武器。键盘无需按住轮盘键。",
        ["zh-TW"] = "按下即使用該位置：使用其中的卡牌或切換為其中的武器。鍵盤無需按住輪盤鍵。",
    };

    internal static readonly T SlotButton = new()
    {
        ["en"] = "Slot {0} button", ["fr"] = "Bouton de l'emplacement {0}", ["de"] = "Taste für Platz {0}",
        ["es"] = "Botón de la casilla {0}", ["it"] = "Tasto dello slot {0}", ["pt-BR"] = "Botão do espaço {0}",
        ["ru"] = "Кнопка ячейки {0}", ["ja"] = "スロット{0}のボタン", ["ko"] = "슬롯 {0} 버튼",
        ["zh-CN"] = "位置 {0} 的按键", ["zh-TW"] = "位置 {0} 的按鍵",
    };

    // Slots 1 to 4.
    internal static readonly T SlotButtonHint = new()
    {
        ["en"] = "The gamepad button that uses this slot while the wheel button is held. Each slot needs its own button.",
        ["fr"] = "Le bouton de la manette qui utilise cet emplacement pendant que le bouton de la roue est maintenu. Chaque emplacement a besoin de son propre bouton.",
        ["de"] = "Die Controller-Taste, die diesen Platz benutzt, während die Radtaste gehalten wird. Jeder Platz braucht eine eigene Taste.",
        ["es"] = "El botón del mando que usa esta casilla mientras mantienes el botón de la rueda. Cada casilla necesita su propio botón.",
        ["it"] = "Il tasto del controller che usa questo slot mentre tieni premuto il tasto della ruota. Ogni slot ha bisogno di un tasto diverso.",
        ["pt-BR"] = "O botão do controle que usa este espaço enquanto o botão da roda está pressionado. Cada espaço precisa de um botão próprio.",
        ["ru"] = "Кнопка геймпада, которая использует эту ячейку, пока удерживается кнопка колеса. У каждой ячейки должна быть своя кнопка.",
        ["ja"] = "ホイールボタンを押している間、このスロットを使うコントローラーのボタン。スロットごとに別のボタンが必要です。",
        ["ko"] = "바퀴 버튼을 누르고 있는 동안 이 슬롯을 사용하는 컨트롤러 버튼입니다. 슬롯마다 다른 버튼이 필요합니다.",
        ["zh-CN"] = "按住轮盘键时,使用此位置的手柄按键。每个位置需要不同的按键。",
        ["zh-TW"] = "按住輪盤鍵時，使用此位置的控制器按鍵。每個位置需要不同的按鍵。",
    };

    // Slots 5 to 8.
    internal static readonly T Slot2ButtonHint = new()
    {
        ["en"] = "The gamepad button that uses this slot while the second wheel is open. Each slot needs its own button.",
        ["fr"] = "Le bouton de la manette qui utilise cet emplacement quand la seconde roue est ouverte. Chaque emplacement a besoin de son propre bouton.",
        ["de"] = "Die Controller-Taste, die diesen Platz benutzt, während das zweite Rad offen ist. Jeder Platz braucht eine eigene Taste.",
        ["es"] = "El botón del mando que usa esta casilla mientras la segunda rueda está abierta. Cada casilla necesita su propio botón.",
        ["it"] = "Il tasto del controller che usa questo slot mentre la seconda ruota è aperta. Ogni slot ha bisogno di un tasto diverso.",
        ["pt-BR"] = "O botão do controle que usa este espaço enquanto a segunda roda está aberta. Cada espaço precisa de um botão próprio.",
        ["ru"] = "Кнопка геймпада, которая использует эту ячейку, пока открыто второе колесо. У каждой ячейки должна быть своя кнопка.",
        ["ja"] = "2つ目のホイールが開いている間、このスロットを使うコントローラーのボタン。スロットごとに別のボタンが必要です。",
        ["ko"] = "두 번째 바퀴가 열려 있는 동안 이 슬롯을 사용하는 컨트롤러 버튼입니다. 슬롯마다 다른 버튼이 필요합니다.",
        ["zh-CN"] = "第二轮盘打开时,使用此位置的手柄按键。每个位置需要不同的按键。",
        ["zh-TW"] = "第二輪盤開啟時，使用此位置的控制器按鍵。每個位置需要不同的按鍵。",
    };

    internal static readonly T Merged = new()
    {
        ["en"] = "One button for both wheels", ["fr"] = "Un bouton pour les deux roues", ["de"] = "Eine Taste für beide Räder",
        ["es"] = "Un botón para ambas ruedas", ["it"] = "Un tasto per entrambe le ruote", ["pt-BR"] = "Um botão para as duas rodas",
        ["ru"] = "Одна кнопка для обоих колёс", ["ja"] = "両方のホイールを1つのボタンで", ["ko"] = "두 바퀴를 버튼 하나로",
        ["zh-CN"] = "一个键打开两个轮盘", ["zh-TW"] = "一個鍵開啟兩個輪盤",
    };

    internal static readonly T MergedHint = new()
    {
        ["en"] = "Holding the wheel button shows both wheels side by side, each slot on its own button (slots 5 to 8 on the D-pad by default). The second wheel's button doesn't apply.",
        ["fr"] = "Maintenir le bouton de la roue affiche les deux roues côte à côte, chaque emplacement sur son propre bouton (les emplacements 5 à 8 sur la croix directionnelle par défaut). Le bouton de la seconde roue ne s'applique pas.",
        ["de"] = "Beim Halten der Radtaste erscheinen beide Räder nebeneinander, jeder Platz auf eigener Taste (Plätze 5 bis 8 standardmäßig auf dem Steuerkreuz). Die Taste des zweiten Rads gilt dann nicht.",
        ["es"] = "Al mantener el botón de la rueda se muestran las dos ruedas juntas, cada casilla en su propio botón (las casillas 5 a 8 en la cruceta por defecto). El botón de la segunda rueda no se usa.",
        ["it"] = "Tenendo premuto il tasto della ruota compaiono le due ruote affiancate, ogni slot sul proprio tasto (gli slot da 5 a 8 sulla croce direzionale di base). Il tasto della seconda ruota non si usa.",
        ["pt-BR"] = "Segurar o botão da roda mostra as duas rodas lado a lado, cada espaço em seu próprio botão (os espaços 5 a 8 no direcional por padrão). O botão da segunda roda não se aplica.",
        ["ru"] = "При удержании кнопки колеса оба колеса видны рядом, у каждой ячейки своя кнопка (ячейки с 5 по 8 по умолчанию на крестовине). Кнопка второго колеса не используется.",
        ["ja"] = "ホイールボタンを押すと両方のホイールが同時に表示され、スロットごとに別のボタンを使います（スロット5から8は初期設定で方向ボタン）。2つ目のホイールのボタンは使われません。",
        ["ko"] = "바퀴 버튼을 누르면 두 바퀴가 나란히 표시되며, 슬롯마다 다른 버튼을 사용합니다(슬롯 5에서 8은 기본으로 방향 버튼). 두 번째 바퀴 버튼은 쓰이지 않습니다.",
        ["zh-CN"] = "按住轮盘键时,两个轮盘并排显示,每个位置使用不同的按键(位置 5 到 8 默认使用方向键)。第二轮盘键不再适用。",
        ["zh-TW"] = "按住輪盤鍵時，兩個輪盤並排顯示，每個位置使用不同的按鍵（位置 5 到 8 預設使用方向鍵）。第二輪盤鍵不再適用。",
    };
}
