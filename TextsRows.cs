using T = System.Collections.Generic.Dictionary<string, string>;

namespace AbilityWheel;

// Setting row texts, part 1: the spell wheel. Spell names are the game's (Items_Spells),
// Interact and Holy Light its input names.
internal static partial class Texts
{
    internal static readonly T WheelButton = new()
    {
        ["en"] = "Wheel button (gamepad)",
        ["fr"] = "Bouton de la roue (manette)",
        ["de"] = "Radtaste (Controller)",
        ["es"] = "Botón de la rueda (mando)",
        ["it"] = "Tasto della ruota (controller)",
        ["pt-BR"] = "Botão da roda (controle)",
        ["ru"] = "Кнопка колеса (геймпад)",
        ["ja"] = "ホイールボタン（コントローラー）",
        ["ko"] = "바퀴 버튼(컨트롤러)",
        ["zh-CN"] = "轮盘键(手柄)",
        ["zh-TW"] = "輪盤鍵（控制器）",
    };

    internal static readonly T WheelButtonHint = new()
    {
        ["en"] = "Hold it and press Y/X/B/A to use that slot. A quick tap still does the button's normal action (RB: Interact). LT is Holy Light, so it's a poor choice.",
        ["fr"] = "Maintenez-le et appuyez sur Y/X/B/A pour utiliser cet emplacement. Un appui bref garde l'action normale du bouton (RB : Interagir). LT est Lumière Sacrée, mieux vaut l'éviter.",
        ["de"] = "Halte sie und drücke Y/X/B/A, um diesen Platz zu benutzen. Kurz antippen behält die normale Aktion (RB: Interagieren). LT ist Heiliges Licht, daher ungeeignet.",
        ["es"] = "Mantenlo y pulsa Y/X/B/A para usar esa casilla. Una pulsación corta hace la acción normal del botón (RB: Interactuar). LT es Luz sagrada, así que no conviene.",
        ["it"] = "Tienilo premuto e premi Y/X/B/A per usare quello slot. Un tocco breve esegue l'azione normale del tasto (RB: Interagisci). LT è Luce sacra, quindi è sconsigliato.",
        ["pt-BR"] = "Segure-o e aperte Y/X/B/A para usar esse espaço. Um toque rápido faz a ação normal do botão (RB: Interagir). LT é Luz Sagrada, então não é uma boa escolha.",
        ["ru"] = "Удерживайте её и нажмите Y/X/B/A, чтобы использовать эту ячейку. Короткое нажатие выполняет обычное действие кнопки (RB: Взаимодействие). LT — это Благодатный огонь, поэтому выбирать её не стоит.",
        ["ja"] = "押しながらY/X/B/Aでそのスロットを使います。短く押すとボタン本来の動作になります（RB：アクション）。LTはホーリーライトなのでおすすめしません。",
        ["ko"] = "누른 채 Y/X/B/A를 누르면 해당 슬롯을 사용합니다. 짧게 누르면 버튼의 원래 동작을 합니다(RB: 상호 작용). LT는 홀리 라이트이므로 추천하지 않습니다.",
        ["zh-CN"] = "按住此键并按 Y/X/B/A 使用对应位置。轻按仍会执行该键原本的动作(RB:交互)。LT 是神圣辉光,不建议使用。",
        ["zh-TW"] = "按住此鍵並按 Y/X/B/A 使用對應位置。輕按仍會執行該鍵原本的動作（RB：互動）。LT 是神聖之光，不建議使用。",
    };

    internal static readonly T ShowWheel = new()
    {
        ["en"] = "Show wheel",
        ["fr"] = "Afficher la roue",
        ["de"] = "Rad anzeigen",
        ["es"] = "Mostrar rueda",
        ["it"] = "Mostra ruota",
        ["pt-BR"] = "Mostrar roda",
        ["ru"] = "Показ колеса",
        ["ja"] = "ホイール表示",
        ["ko"] = "바퀴 표시",
        ["zh-CN"] = "轮盘显示",
        ["zh-TW"] = "輪盤顯示",
    };

    internal static readonly T ShowWheelHint = new()
    {
        ["en"] = "When the wheel shows in the bottom-right corner during gameplay. Always shown in the Tarot and Equipment menus.",
        ["fr"] = "Quand la roue s'affiche en bas à droite pendant le jeu. Toujours affichée dans les menus Tarot et Équipement.",
        ["de"] = "Wann das Rad im Spiel unten rechts erscheint. In den Menüs Tarot und Ausrüstung immer sichtbar.",
        ["es"] = "Cuándo se muestra la rueda abajo a la derecha durante el juego. Siempre visible en los menús Tarot y Equipamiento.",
        ["it"] = "Quando la ruota compare in basso a destra durante il gioco. Sempre visibile nei menu Tarocchi ed Equipaggiamento.",
        ["pt-BR"] = "Quando a roda aparece no canto inferior direito durante o jogo. Sempre visível nos menus Tarô e Equipamento.",
        ["ru"] = "Когда колесо видно в правом нижнем углу во время игры. В меню Таро и Инвентарь видно всегда.",
        ["ja"] = "ゲーム中に右下へホイールを表示するタイミング。タロットと装備のメニューでは常に表示されます。",
        ["ko"] = "게임 중 오른쪽 아래에 바퀴를 표시하는 시점입니다. 타로 및 장비 메뉴에서는 항상 표시됩니다.",
        ["zh-CN"] = "游戏中何时在右下角显示轮盘。塔罗菜单和装备菜单中始终显示。",
        ["zh-TW"] = "遊戲中何時在右下角顯示輪盤。塔羅牌和裝備選單中始終顯示。",
    };

    // Choices of Show wheel and Button labels.
    internal static readonly T Always = new()
    {
        ["en"] = "Always", ["fr"] = "Toujours", ["de"] = "Immer", ["es"] = "Siempre", ["it"] = "Sempre",
        ["pt-BR"] = "Sempre", ["ru"] = "Всегда", ["ja"] = "常に", ["ko"] = "항상", ["zh-CN"] = "始终", ["zh-TW"] = "始終",
    };

    // While the wheel button is held. Short: a longer one runs over the row's description.
    internal static readonly T WhileHeld = new()
    {
        ["en"] = "While held", ["fr"] = "En maintenant", ["de"] = "Beim Halten", ["es"] = "Al mantener",
        ["it"] = "Tenendo premuto", ["pt-BR"] = "Ao segurar", ["ru"] = "При удержании", ["ja"] = "押している間",
        ["ko"] = "누르는 동안", ["zh-CN"] = "按住时", ["zh-TW"] = "按住時",
    };

    internal static readonly T Never = new()
    {
        ["en"] = "Never", ["fr"] = "Jamais", ["de"] = "Nie", ["es"] = "Nunca", ["it"] = "Mai",
        ["pt-BR"] = "Nunca", ["ru"] = "Никогда", ["ja"] = "表示しない", ["ko"] = "안 함", ["zh-CN"] = "从不", ["zh-TW"] = "從不",
    };
}
