import { useState } from "react"

type ResultProps = {
    handleStatus: (status: string) => void
    score: { time: number, correct: number, incorrect: number }
    handleScore: (correctCheck: boolean, correctNum?: number, timer?: number, reset?: boolean) => void
}

export default function Result({handleStatus, score, handleScore}: ResultProps) {
    const [result, setResult] = useState({
        speed: Math.floor(score.correct / (score.time / 60)),
        accuracy: Math.floor((100 / (score.correct + score.incorrect)) * score.correct),
        incorrect: score.incorrect
    })
    const [style, setStyle] = useState({opacity: false, shadow: false})

    function handleClick() {
        setStyle({...style, shadow: true})
        var timeout = setTimeout(() => {
            setStyle({opacity: true, shadow: false})
        }, 500);
        var timeout = setTimeout(() => {
            handleScore(true, 0, 0, true)
            handleStatus("playing")
        }, 1500);
    }

    return <div className={`${style.opacity && "opacity-0"} transition duration-500 ease-in-out flex flex-col justify-center items-center animate-fadein`}>
        <h3 className="font-bold text-4xl">RESULT</h3>
        <h1 className="text-[6rem] font-bold -mt-4">{result.speed}/LPM</h1>
        <p className="-mt-4 mb-8">{"(Letter Per Minute)"}</p>
        <p><span className="text-slate-950 bg-indigo-600 px-2">TIMER</span> {score.time} Sec</p>
        <p><span className="text-slate-950 bg-indigo-600 px-2">ACCURACY</span> {result.accuracy}%</p>
        <p><span className="text-slate-950 bg-indigo-600 px-2">CORRECT</span> {score.correct}</p>
        <p><span className="text-slate-950 bg-indigo-600 px-2">INCORRECT</span> {result.incorrect}</p>
        <button className={`${style.shadow && "my-shadow"} transition duration-500 ease-in-out border-2 border-indigo-600 px-8 py-2 mt-8 cursor-pointer focus:outline-0`} onClick={handleClick}>REPLAY</button>
    </div>
}