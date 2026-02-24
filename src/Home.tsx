import { useEffect, useState } from "react"
import Menu from "./components/Menu";
import Playing from "./components/Playing";
import Result from "./components/Result";

export default function Home() {
    const [status, setStatus] = useState("menu")
    const [score, setScore] = useState({time: 0, correct: 0, incorrect: 0})
    
    function handleStatus(status: string) {
        setStatus(status)
    }

    function handleScore(correctCheck: boolean, correctNum: number = 0, timer: number = 0, reset: boolean = false) {
        if (reset) {
            setScore({time: 0, correct: 0, incorrect: 0})
        } else {
            setScore({time: timer, correct: correctNum, incorrect: score.incorrect + (!correctCheck ? 1 : 0)})
        }
    }
    
    let view;
    switch (status) {
        case "playing":
            view = <Playing handleScore={handleScore} handleStatus={handleStatus} />
            break;
        case "result":
            view = <Result handleStatus={handleStatus} score={score} handleScore={handleScore} />
            break;
        default:
            view = <Menu handleStatus={handleStatus} />
            break;
    }

    return <div className="text-indigo-600">{view}</div>
}