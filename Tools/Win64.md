# Переносимая сборка 2.0-dev для Windows x64

Для игры распакуй весь архив в отдельную папку. Открой `PixelZombieSurvivor.exe`. Рядом должны остаться `PixelZombieSurvivor_Data`, `MonoBleedingEdge`, `UnityPlayer.dll` и другие файлы. Устанавливать Unity и .NET для игры не нужно.

## Как собрана эта версия

Используется Windows-плеер Mono из [собственного релиза 1.2](https://github.com/vanseeeee/pixel-zombie-survivor/releases/tag/v1.2) на Unity 6000.6.7f1. Цифры версии в свойствах системного файла могут остаться прежними. Игровая сборка `Assembly-CSharp.dll` заново компилируется из текущих скриптов, включая проверку запуска. Графика и описания локаций идут в StreamingAssets. В меню и HUD используется встроенная таблица пикселей Outpost Grid из typeface.py.

Сцену Arena, библиотеки движка и префабы берём из исходного плеера. Скрипт проверяет SHA-256 исходного ZIP, работает во временном каталоге и сохраняет старую схему сериализации. В момент загрузки он заполняет каталог данными 2.0 и связывает новые варианты с существующими префабами. При смене сцены, префабов, зависимостей, версии Unity или схемы полей используй стандартную сборку через редактор и Tools/verify-windows.ps1.

## Повторная сборка

Выполнено с .NET Runtime 8.0.13, компилятором Roslyn из Microsoft.Net.Compilers.Toolset 4.12.0, Python 3.12, PyYAML и fontTools. Передай в команду фактические пути к распакованным инструментам. Папка назначения и ZIP должны быть новыми.

```sh
python Tools/assemble_win64.py PixelZombieSurvivor-1.2-win64.zip /path/to/dotnet /path/to/tasks/netcore/bincore/csc.dll Builds/Portable
python Tools/package_win64.py Builds/Portable Builds/PixelZombieSurvivor-2.0-Outpost-R2-Win64.zip
```

## Проверка установленного плеера

Из папки с игрой выполни в PowerShell

```powershell
$process = Start-Process -FilePath '.\PixelZombieSurvivor.exe' -ArgumentList '-batchmode -nographics -pzs-check -logFile startup.txt' -Wait -PassThru
if ($process.ExitCode -ne 0 -or !(Select-String -Path startup.txt -SimpleMatch 'result=PASS' -Quiet)) { throw 'Проверка запуска не пройдена' }
```

Этот режим пропускает меню. Он проверяет наличие оружия, каталога, атласа, готовность игрока, переход по всем шести секторам и возврат на базу, видимость военного окружения, соответствие шести пар ламп и отражений, старт волны и появление врагов. При обычном запуске без аргументов игрок сам выбирает режим в меню.
