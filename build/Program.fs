open Fake.Core
open Fake.Core.TargetOperators
open Fake.JavaScript
open Fake.DotNet
open Fake.IO

module BuildParameters =
    let common (defaults: MSBuild.CliArguments) =
        { defaults with
            Verbosity = Some MSBuildVerbosity.Minimal
            // see https://github.com/fsprojects/FAKE/issues/2515#issue-622856864
            // this avoids Fake to crasing while trying to load MSBuild 15.0:
            DisableInternalBinLog = true }

let runFable args =
    DotNet.exec id "fable" args
    |> fun res ->
        if not res.OK then
            failwithf "ExitCode was %i" res.ExitCode

let initTargets () =
    Target.create "YarnInstall" <| fun _ -> Yarn.install id

    Target.create "DotNetRestore"
    <| fun _ ->
        DotNet.restore
            (fun o ->
                { o with
                    MSBuildParams = BuildParameters.common o.MSBuildParams })
            "src"

    Target.create "CleanFable" <| fun _ -> Shell.cleanDir "release"

    Target.create "BuildDotnet"
    <| fun _ ->
        DotNet.build
            (fun o ->
                { o with
                    MSBuildParams = BuildParameters.common o.MSBuildParams })
            "src"

    Target.create "BuildFable" <| fun _ -> runFable "src --outDir release"

    Target.create "BuildFableWithWebpack"
    <| fun _ -> runFable "src --outDir release --run webpack"

    Target.create "WatchFable" <| fun _ -> runFable "watch src --outDir release"

    Target.create "WatchFableWithWebpack"
    <| fun _ -> runFable "watch src --outDir release --runWatch webpack"

    Target.create "Webpack" ignore
    Target.create "Default" ignore

let buildTargetTree () =
    "CleanFable" ?=> "BuildFable" |> ignore
    "CleanFable" ?=> "BuildFableWithWebpack" |> ignore
    "CleanFable" ?=> "WatchFable" |> ignore
    "CleanFable" ?=> "WatchFableWithWebpack" |> ignore

    "DotNetRestore" ?=> "BuildDotnet" |> ignore
    "DotNetRestore" ?=> "BuildFable" |> ignore
    "DotNetRestore" ?=> "BuildFableWithWebpack" |> ignore
    "DotNetRestore" ?=> "WatchFableWithWebpack" |> ignore

    "YarnInstall" ?=> "BuildFableWithWebpack" |> ignore
    "YarnInstall" ?=> "WatchFableWithWebpack" |> ignore

    "YarnInstall" ==> "Webpack" |> ignore
    "CleanFable" ==> "Webpack" |> ignore
    "DotNetRestore" ==> "Webpack" |> ignore
    "BuildFableWithWebpack" ==> "Webpack" |> ignore

    "CleanFable" ==> "Default" |> ignore
    "DotNetRestore" ==> "Default" |> ignore
    "BuildFable" ==> "Default" |> ignore

[<EntryPoint>]
let main argv =
    argv
    |> Array.toList
    |> Context.FakeExecutionContext.Create false "build.fsx"
    |> Context.RuntimeContext.Fake
    |> Context.setExecutionContext

    initTargets ()
    buildTargetTree ()

    Target.runOrDefault "Default"
    0
