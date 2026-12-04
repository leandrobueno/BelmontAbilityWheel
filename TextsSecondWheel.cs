using T = System.Collections.Generic.Dictionary<string, string>;

namespace AbilityWheel;

// Setting row texts: the second wheel (the weapon wheel before 1.9.0, when it only took weapons).
// Potion is the game's word (its settings' potions).
internal static partial class Texts
{
    internal static readonly T SecondWheel = new()
    {
        ["en"] = "Second wheel", ["fr"] = "Seconde roue", ["de"] = "Zweites Rad", ["es"] = "Segunda rueda",
        ["it"] = "Seconda ruota", ["pt-BR"] = "Segunda roda", ["ru"] = "Второе колесо", ["ja"] = "2つ目のホイール",
        ["ko"] = "두 번째 바퀴", ["zh-CN"] = "第二轮盘", ["zh-TW"] = "第二輪盤",
    };

    internal static readonly T SecondWheelHint = new()
    {
        ["en"] = "Four more slots (5 to 8) for cards or weapons: hold the second wheel's button and press a slot's button. Add them in the Tarot or Equipment menu with L3.",
        ["fr"] = "Quatre emplacements de plus (5 à 8) pour des cartes ou des armes : maintenez le bouton de la seconde roue et appuyez sur le bouton d'un emplacement. Ajoutez-les avec L3 dans le menu Tarot ou Équipement.",
        ["de"] = "Vier weitere Plätze (5 bis 8) für Karten oder Waffen: Halte die Taste des zweiten Rads und drücke die Taste eines Platzes. Im Menü Tarot oder Ausrüstung mit L3 hinzufügen.",
        ["es"] = "Cuatro casillas más (5 a 8) para cartas o armas: mantén el botón de la segunda rueda y pulsa el botón de una casilla. Añádelas con L3 en el menú Tarot o Equipamiento.",
        ["it"] = "Altri quattro slot (da 5 a 8) per carte o armi: tieni premuto il tasto della seconda ruota e premi il tasto di uno slot. Aggiungile con L3 nel menu Tarocchi o Equipaggiamento.",
        ["pt-BR"] = "Mais quatro espaços (5 a 8) para cartas ou armas: segure o botão da segunda roda e aperte o botão de um espaço. Adicione com L3 no menu Tarô ou Equipamento.",
        ["ru"] = "Ещё четыре ячейки (с 5 по 8) для карт или оружия: удерживайте кнопку второго колеса и нажмите кнопку ячейки. Добавляются в меню Таро или Инвентарь через L3.",
        ["ja"] = "カードや武器を入れられるスロットがさらに4つ（5から8）：2つ目のホイールのボタンを押しながらスロットのボタンを押します。タロットまたは装備メニューでL3を押して追加します。",
        ["ko"] = "카드나 무기를 넣을 수 있는 슬롯 4개(5에서 8)를 더 사용합니다: 두 번째 바퀴 버튼을 누른 채 슬롯 버튼을 누르세요. 타로 또는 장비 메뉴에서 L3로 추가합니다.",
        ["zh-CN"] = "另外 4 个位置(5 到 8),可放入卡牌或武器:按住第二轮盘键再按对应位置的按键。在塔罗菜单或装备菜单中按 L3 放入。",
        ["zh-TW"] = "另外 4 個位置（5 到 8），可放入卡牌或武器：按住第二輪盤鍵再按對應位置的按鍵。在塔羅牌或裝備選單中按 L3 加入。",
    };

    internal static readonly T SecondButton = new()
    {
        ["en"] = "Second wheel button (gamepad)", ["fr"] = "Bouton de la seconde roue (manette)",
        ["de"] = "Taste des zweiten Rads (Controller)", ["es"] = "Botón de la segunda rueda (mando)",
        ["it"] = "Tasto della seconda ruota (controller)", ["pt-BR"] = "Botão da segunda roda (controle)",
        ["ru"] = "Кнопка второго колеса (геймпад)", ["ja"] = "2つ目のホイールのボタン（コントローラー）",
        ["ko"] = "두 번째 바퀴 버튼(컨트롤러)", ["zh-CN"] = "第二轮盘键(手柄)", ["zh-TW"] = "第二輪盤鍵（控制器）",
    };

    internal static readonly T SecondButtonHint = new()
    {
        ["en"] = "Default: hold the wheel button, then also hold LB; LB on its own still drinks a potion. Any other button: hold it on its own and press Y/X/B/A, and a tap still does its normal action. With LB, LB never drinks a potion. Can't be the wheel button itself.",
        ["fr"] = "Par défaut : maintenez le bouton de la roue, puis aussi LB ; LB seul boit toujours une potion. Autre bouton : maintenez-le seul et appuyez sur Y/X/B/A ; un appui bref garde son action normale. Avec LB, LB ne boit plus jamais de potion. Ne peut pas être le bouton de la roue.",
        ["de"] = "Standard: Halte die Radtaste und dann zusätzlich LB; LB allein trinkt weiterhin einen Trank. Andere Taste: Halte sie allein und drücke Y/X/B/A; kurz antippen behält ihre normale Aktion. Mit LB trinkt LB nie einen Trank. Darf nicht die Radtaste sein.",
        ["es"] = "Por defecto: mantén el botón de la rueda y luego también LB; LB solo sigue bebiendo una poción. Otro botón: mantenlo solo y pulsa Y/X/B/A; una pulsación corta hace su acción normal. Con LB, LB nunca bebe pociones. No puede ser el botón de la rueda.",
        ["it"] = "Predefinito: tieni premuto il tasto della ruota, poi anche LB; LB da solo beve ancora una pozione. Altro tasto: tienilo premuto da solo e premi Y/X/B/A; un tocco breve esegue la sua azione normale. Con LB, LB non beve mai pozioni. Non può essere il tasto della ruota.",
        ["pt-BR"] = "Padrão: segure o botão da roda e depois também LB; LB sozinho continua bebendo uma poção. Outro botão: segure-o sozinho e aperte Y/X/B/A; um toque rápido faz a ação normal dele. Com LB, LB nunca bebe poções. Não pode ser o botão da roda.",
        ["ru"] = "По умолчанию: удерживайте кнопку колеса, затем ещё LB; LB отдельно по-прежнему пьёт зелье. Другая кнопка: удерживайте её отдельно и нажмите Y/X/B/A; короткое нажатие выполняет её обычное действие. С LB кнопка LB никогда не пьёт зелья. Нельзя выбрать кнопку колеса.",
        ["ja"] = "初期設定：ホイールボタンを押しながらLBも押します。LBだけならポーションを使います。他のボタン：そのボタンだけを押しながらY/X/B/Aを押します。短く押すと本来の動作になります。LBにするとLBでポーションを使えなくなります。ホイールボタンと同じボタンは選べません。",
        ["ko"] = "기본: 바퀴 버튼을 누른 채 LB도 누릅니다. LB만 누르면 물약을 마십니다. 다른 버튼: 그 버튼만 누른 채 Y/X/B/A를 누르며, 짧게 누르면 원래 동작을 합니다. LB로 하면 LB로 물약을 마시지 않습니다. 바퀴 버튼과 같을 수 없습니다.",
        ["zh-CN"] = "默认:按住轮盘键后再按住 LB,单独按 LB 仍是使用药水。选择其他按键时,单独按住该键并按 Y/X/B/A,轻按仍会执行该键原本的动作。选择 LB 时,LB 不会再使用药水。不能与轮盘键相同。",
        ["zh-TW"] = "預設：按住輪盤鍵後再按住 LB，單獨按 LB 仍是使用藥水。選擇其他按鍵時，單獨按住該鍵並按 Y/X/B/A，輕按仍會執行該鍵原本的動作。選擇 LB 時，LB 不會再使用藥水。不能與輪盤鍵相同。",
    };

    internal static readonly T WheelThenLB = new()
    {
        ["en"] = "Wheel button + LB", ["fr"] = "Bouton de la roue + LB", ["de"] = "Radtaste + LB",
        ["es"] = "Botón de la rueda + LB", ["it"] = "Tasto della ruota + LB", ["pt-BR"] = "Botão da roda + LB",
        ["ru"] = "Кнопка колеса + LB", ["ja"] = "ホイールボタン + LB", ["ko"] = "바퀴 버튼 + LB",
        ["zh-CN"] = "轮盘键 + LB", ["zh-TW"] = "輪盤鍵 + LB",
    };

    // In the Tarot and Equipment menus, while a slot is being chosen: the button that turns to the
    // other wheel's four slots.
    internal static readonly T OtherWheel = new()
    {
        ["en"] = "Other wheel", ["fr"] = "Autre roue", ["de"] = "Anderes Rad", ["es"] = "Otra rueda",
        ["it"] = "Altra ruota", ["pt-BR"] = "Outra roda", ["ru"] = "Другое колесо", ["ja"] = "もう一方のホイール",
        ["ko"] = "다른 바퀴", ["zh-CN"] = "另一个轮盘", ["zh-TW"] = "另一個輪盤",
    };
}
