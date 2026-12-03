---
name: recipe-system
description: "Перенос Recipe Editor и выполнения рецептов из ArdisCVDMaster (начат 11.11.2026): все решения пользователя по объёму, железу, формату, МВ, авариям, блокировкам, Stop"
metadata:
  type: project
---

11.11.2026 пользователь попросил перенести Recipe Editor из ArdisCVDMaster «полностью, такой же дизайн, но под наши датчики». Источник: `/Users/sennix/Desktop/ArdisCVDMaster/ArdisCVDMaster/RecipeEditor.cs`, `RecipeEditor.Designer.cs`, `RecipieSelector.cs`, `data/StepData.cs`; автомат — `ArdisControlForm.cs` (SuperCycle_Tick 420..640, AutomodeOn 1095..1230, RecipeOpen 1416, PauseOn 2140) и `modules_logic/{Gases,ChamberPressure,MWPower,Valves}.cs` (CalculateAutomode: Init + (End-Init)/StepSeconds·tick).

**Решения пользователя (все — его ответы, не мои догадки):**
- Объём: Editor + выполнение рецепта в Automatic Mode. Recipe Recorder НЕ переносится.
- Строки без железа (Plenum, DC Bias U/I, Rod Pos/speed, Tuner left/right/Autotune, Bubbler, GPV9–16, VPV3, VPV8, входы PS1/PS2/Rod Line): **скрыть, места оставить** (Visible = false, раскладка Master не двигается).
- Chamber PID direct mode у нас ЕСТЬ (`ChamberPid.DirectMode/DirectValue`, 0..5000) — показать и выполнять.
- Формат: совместимый XML `List<StepItemData>` как в Master, старые рецепты открываются.
- МВ в редакторе в **kW** (MW Inc Init/End); Reflected alarm/abort в W, как в Process Parameters.
- МВ в шаге: рецепт **сам включает Preheat, шаг ждёт** (таймер стоит) до FilamentPreheatDone, потом MICROWAVE и дальше.
- Alarm/Abort шага **заменяют пороги в ПЛК** на старте каждого шага; после рецепта возвращаются пороги Process Parameters.
- Блокировки (VPV4+VPV5, турбо без VPV7/форвакуума, форвакуум off при крутящемся турбо): **пауза + сообщение**, запрещённая команда не выполняется.
- Турбо, ждущий давления < 2 Torr: **рецепт ждёт сам** (таймер шага стоит, надпись waiting), запускает турбо при выполнении условий.
- Stop без «Continue Manual Mode»: **как Master, но безопасно** — МВ/Preheat off, газы 0, все клапаны закрыть, турбо стоп, вода off; форвакуум off только если турбо стоит, иначе остаётся с сообщением. С галкой — переход в Manual Run, всё как есть.
- Ручные группы во время рецепта **выключены**; доступны Pause/Stop.
- Предустановка PID камеры (см. [[chamber-pid-preset]]): взводится **на старте шага**, если уставка давления или газы изменились относительно предыдущего шага (по Init).

См. [[ardis-reference-projects]], [[ardis-cvdcore-working-style]].

**Что сделано 11.11.2026 (отредактировано, НЕ собрано):**
- `data/StepData.cs` — `StepItemData` + `DataSerializer` из Master без комментариев и без кода MemoryMappedFile. XML совместим (корень `ArrayOfStepItemData`).
- `RecipeEditor.Designer.cs` / `RecipeSelector.Designer.cs` — копии из Master, изменён только namespace. `RecipeEditor.cs` — логика Master; подгонка в `AdaptToMachine()`. **В дизайнере Master строки AR и H22, GPV5/GPV6 и GCF AR уже были скрыты** — у нас эти газы и клапаны есть, поэтому показаны. Скрыты: Bias U/I, DC Bias Enable, Tuner/Autotune (+ то, что было скрыто в Master: Plenum, Rod, Bubbler, GPV9–16, VPV3/8, PS1/PS2/Rod Line, abort для Sample, GCF H22). Пределы газов = `PLC210GasFlowClient.FullScaleSccm`, давление ≤ 500 Torr (как на главном окне), MW Inc 0..10 kW.
- Исправлены баги Master: H22 abort брался из H2_AbortEn, GPV15 сохранялся из Valve_14, первый «Insert Step After» сразу вставлял шаг, часы > 23 терялись (StepDuration.Hours), TimeSpan.Parse падал на ≥ 24 ч, нет исключений на значениях вне диапазона (clamp).
- Рецепты лежат в `<exe>\recipes\` (`RecipeEditor.RecipeFolder`); меню File → Recipe Editor добавляется кодом (`AddRecipeEditorMenu`).
- Исполнитель — `MainForm.Recipe.cs` (partial MainForm), такт = SuperCycle 1 с, `RecipeTick()` вызывается до `PushChamberChannel`. Рампа как в Master: Init + (End−Init)·k/N, шаг длится max(1, N) тактов; таймер шага стоит на паузе и при ожидании (preheat, турбо, VPV4/5 переключение). Open отказывает загрузить рецепт, если MW > 10 kW (подсказка: рецепт Master в Ваттах), газ выше шкалы или давление > 500.
- Ожидание VPV4↔VPV5: при смене шаг сначала закрывает одну, открывает другую только когда обратная связь показала закрытой — моё решение, у пользователя не спрошено.
- Газ-поток для PID: рецепт пишет рампу в спиннеры `_gasSetpoint`, затем `UpdateChamberGasFlow()` (механизм сдвига выхода PID от другой сессии 11.11.2026); предустановка `ArmChamberPreset()` взводится, когда фактическая маска газовых клапанов совпала с шагом.

**Ответы пользователя 11.11.2026:**
- Прогрев — **отдельная галка «MW Preheat»** в шаге (Logic Output, на месте скрытого DC Bias Enable; создаётся кодом в `AdaptToMachine`). Поле XML `MWPower.Preheat_Enable` — новое, Master его просто игнорирует, старые рецепты читаются как false. Логика: MWPower Enable → прогрев + ожидание + MICROWAVE; только MW Preheat → MICROWAVE off, Preheat держится (без ожидания); ни одной галки → MICROWAVE и Preheat off. Блокировки прогрева: Abort, МВ-трип, неизвестное состояние аварий, генератор не отвечает (форвакуум/вода — только для MICROWAVE).
- Входы в новом шаге — **выключены, как в Master** (оставлено сознательно, хотя шаг заменяет пороги и без галок ПЛК входы не проверяет).
- PID Direct после рецепта — **оставлять как есть** (как в последнем шаге).
- Не обсуждалось: GCF шага только хранится.

**МВ-трип (11.11.2026, по договорённости с сессией ardiscvdcore-29):** неисправность генератора теперь не Abort, а отдельный трип `PLC210AlarmClient.State.MicrowaveTripped` (бит 0x0020 awHolding[292]), сброс — `PLC210AlarmClient.RequestReset()` из Fault Status. Пока трип или Abort активны, HMI **не должен** слать RequestPreheat(true)/RequestMicrowave(true): ПЛК держит `xMwInhibit`, пока бит в awHolding[192] равен 1, и Preheat «залипает» до STOP. Поэтому `DescribeMicrowaveHardBlocker` первым делом проверяет AbortActive и MicrowaveTripped (→ пауза с сообщением), а при снятии паузы сбрасывается `_autoMicrowaveRequested`.

**16.11.2026, Compressed Air в рецепте:** после добавления девятого входа (`InputCda = 8`) `PushStepThresholds` падал с IndexOutOfRange (массив входов шага — 8 штук, цикл шёл до `InputCount`). Решение пользователя: шаг рецепта CDA **не трогает**, действует значение из Process Parameters; цикл идёт по `inputs.Length`. Строки Compressed Air в Recipe Editor нет.

**27.11.2026, тестовый рецепт `recipes/Test_H2_MW.xml`** (копия и в `bin/Release/recipes`): по просьбе пользователя вода включается не с начала, а отдельным шагом «Water on» (60 с) прямо перед шагом Preheat; MW 1 kW 2 мин при 50 Torr, H2 200 sccm (давление и мощность — ответы пользователя). После MW вода остаётся включённой до конца.

**02.12.2026, галка «Continue Manual Mode» убрана** (просьба пользователя), на её месте кнопки `StepPrevious` / `StepNext` («◀ Prev Step» / «Next Step ▶», Designer). Ответы пользователя:
- Stop спрашивает: диалог `AskHowToStop()` с кнопками Continue Manually / Shut Down / Cancel (фокус на Cancel). Конец рецепта и остановка по Abort — всегда в Manual Run (как было при включённой по умолчанию галке).
- Prev как в плеере: если шаг идёт ≥ 3 с (`PreviousStepWindowSeconds`, число выбрал я) — перезапуск текущего шага, иначе — переход к предыдущему (на первом — перезапуск). Next — следующий шаг с начала, на последнем — «Finish the recipe?» → `FinishRecipe()`.
- Всегда подтверждение Yes/No; работают и во время выполнения, и на паузе; пауза после перехода сохраняется. Активны только при `_autoActive` (`ApplyManualRunGate`).
- Переход = `BeginRecipeStep()` сразу: пороги шага в ПЛК, рампа с Init, `_autoPreviousStep` = реально шедший шаг (для предустановки PID). Если шаг сменился, пока открыт диалог, переход отменяется.

**02.12.2026, длительность шага в Recipe Editor:** выпадающие списки минут/секунд заменены на `TimeSpinner` (новый `TimeSpinner.cs`, наследник NumericUpDown; часы `HourTextBox` — тоже он, 0..1000). Поведение выбрал я (пользователь: «не знаю как должно быть удобно, но не выпадающим списком»): две цифры, стрелки/колесо/клавиши ±1 за щелчок, перенос через 59 в старший разряд (секунды → минуты → часы) и заём обратно, ввод с клавиатуры с выделением всего текста при входе. Значение пишется в шаг сразу (`StepDuration_ValueChanged`, флаг `bLoadingDuration` против записи во время загрузки шага), Total пересчитывается сразу.

**03.12.2026, Recipe Editor: перетаскивание шагов и «Insert Step Before»** (просьба пользователя; отредактировано, не собрано). Кнопка `InsertBeforeButton` добавлена в Designer над «Insert Step After», остальные кнопки группы Steps сдвинуты на 30 px вниз. Вставка до/после — общий `InsertStep()`, тот же двухшаговый режим (ввод имени → «Insert»). Мои решения: после вставки выделяется новый шаг (раньше `Step` указывал на новый шаг, а на экране оставался старый — правки старого уходили в новый); текст кнопки после вставки возвращается к «Insert Step After» (было «Insert After»). Перетаскивание мышью в `StepItemlistBox`: линия-маркер места вставки, автопрокрутка у краёв, после броска выделен перенесённый шаг. Комментарий рецепта живёт в `StepArray[0].StepComments` — при вставке/переносе на место 0 он переносится на новый первый шаг, у бывшего первого очищается. Имена шагов («3 Step») не перенумеровываются.

**03.12.2026, Recipe Editor: предупреждение о несохранённых изменениях** (просьба пользователя; отредактировано, не собрано). `bIsModified` для этого непригоден: `UpdateStepSettings` висит на `Leave` почти всех полей и ставит флаг от простого прохода фокусом, а Load ставит его в true сразу. Поэтому «изменено» = XML рецепта (`DataSerializer.ToXml`) отличается от снимка `savedXml`, снятого после New, после Open (уже с ограничением значений по пределам полей) и после успешного сохранения. Перед сравнением вызывается `UpdateStepSettings` — правка в поле, из которого ушли сразу в меню, иначе не попала бы в шаг (у пунктов меню `Leave` не срабатывает). New / Open / закрытие окна: если изменено — Yes/No/Cancel «Save them before …?» (по умолчанию Cancel); Yes без имени файла открывает Save As, отказ в нём отменяет действие. Чистый рецепт: New/Open без вопросов, при закрытии остаётся старое «Do you want to Exit?» из Master. При выходе из всей программы (`AppExiting`) — только Yes/No, отменить выход отсюда нельзя (моё решение). Пункт Exit больше не блокирует выход сообщением «Recipe Modified!», а идёт через тот же FormClosing.
Заголовок окна (03.12.2026, просьба пользователя «название рецепта и Unsaved, или как правильно»): `Test_H2_MW (Unsaved) - Recipe Editor` — имя файла без расширения; сначала была звёздочка, пользователь выбрал слово, новый рецепт — `Untitled`, без рецепта — `Recipe Editor`. `UpdateTitle()` сравнивает с тем же `savedXml`; зовётся в конце `UpdateStepSettings`, после вставки/переноса/удаления/переименования шага, смены длительности, New/Open (через `MarkSaved`) и сохранения. Пометка у поля появляется после ухода из него (`Leave`), у длительности — сразу.

**03.12.2026, выбор рецепта в Automatic Mode из любой папки** (просьба пользователя; не собрано). В `RecipeSelector` последний пункт списка — «Open from folder...», и справа от списка кнопка-папка `folderButton` (глиф ``, без шрифта иконок — текст «...»; список сужен 398 → 364 px в Designer). Оба открывают проводник (`OpenFileDialog`, только *.xml, старт в `recipes\` или в папке последнего выбранного). Выбранный файл добавляется в список полным путём, комментарий показывается как обычно. `fname` теперь всегда полный путь; `MainForm.RecipeOpen_Click` делает `Path.Combine(RecipeFolder, path)`, что для абсолютного пути возвращает его же, поэтому MainForm не менялся. Отмена проводника возвращает прежний выбор.
Тот же день, по просьбе «увеличь список и пункты, мелко попадать»: список `comboBox1` — шрифт 12 bold, `OwnerDrawFixed` с `ItemHeight = 30` (рисует `comboBox1_DrawItem`, длинные пути с многоточием в середине), `DropDownList` — открывается щелчком в любом месте поля, вписать текст нельзя; подсказка «Choose a recipe» (было «Chose») рисуется, когда ничего не выбрано. Кнопка-папка квадратная по высоте списка, выравнивание по правому краю поля комментариев — в `RecipeSelector_Load` (высота списка известна только на месте).
