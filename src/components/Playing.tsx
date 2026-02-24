import { useEffect, useRef, useState } from "react"

type PlayingProps = {
    handleScore: (correctCheck: boolean, correctNum?: number, timer?: number, reset?: boolean) => void
    handleStatus: (status: string) => void
}

const allWords = "voluptatum mollit in magna expedita aliquet occaecat cras repellendus ea debitis dapibus consequat hic eiusmod minim itaque consectetur adipiscing sunt impedit aute occaecati venenatis ut fugiat aliquip possimus officiis cupiditate deleniti laborum maiores blanditiis do rerum temporibus odio proident dolor recusandae saepe cupidatat aliqua autem voluptas laboris delectus et facere non lorem ducimus veniam nostrud voluptate perferendis elit cumque atque excepturi placeat est velit consequatur fuga ipsum nobis sed erat ad amet irure tenetur ante ex eu officia necessitatibus commodi reprehenderit nulla tempor aut esse eveniet ullamco enim sit dolore accusamus nam similique exercitation nisi soluta labore sapiente accusantium sequi distinctio illum pariatur quisquam vel deserunt excepteur veritatis animi iusto optio incidunt assumenda qui corporis exercitationem asperiores eaque voluptatem dicta rem explicabo cillum quas architecto inventore obcaecati corrupti sint suscipit molestiae quaerat quibusdam dolorum quasi utamur finibus facilis adipisci modi reiciendis totam"
const wordsArray = allWords.split(" ")
const number = Array.from({ length: 50 }, (_, i) => i);
for (let i = number.length - 1; i > 0; i--) {
    const j = Math.floor(Math.random() * (i + 1));
    [number[i], number[j]] = [number[j], number[i]];
}

export default function Playing({handleScore, handleStatus}: PlayingProps) {
    const [words, setWords] = useState<string[]>(number.map(num => wordsArray[num + (Math.floor(Math.random() * 92))]))
    const [sentence, setSentence] = useState(words?.join(" "))
    const [style, setStyle] = useState({opacity: false, shadow: false, scale: false})
    const [play, setPlay] = useState(false)
    const [timer, setTimer] = useState(0)
    const [typing, setTyping] = useState("")
    const [incorrect, setIncorrect] = useState(false)
    const [typingNum, setTypingNum] = useState(0)
    const inputRef = useRef<HTMLInputElement>(null)
    const intervalRef = useRef<number | undefined>(undefined)

    function handleChange(e: React.ChangeEvent<HTMLInputElement>) {
        if (e.target.value[e.target.value.length - 1] === sentence[e.target.value.length - 1]) {
            if (incorrect) {
                if (e.target.value.length === typing.length - 2) {
                    setTyping(typing.slice(0, typing.length - 1))
                    e.target.value = typing.slice(0, typing.length - 1)
                } else {
                    if (e.target.value.length !== typing.length - 1 && e.target.value.length === typingNum + 1) {
                        setTypingNum(typingNum + 1)
                    }
                    setTyping(e.target.value)
                }

            } else {
                if (e.target.value.length !== typing.length - 1 && e.target.value.length === typingNum + 1) {
                    setTypingNum(typingNum + 1)
                }
                setTyping(e.target.value)
            }
            setIncorrect(false)

            if (e.target.value === sentence) {
                handleScore(true, sentence.length, timer)
                var timeout = setTimeout(() => {
                    setStyle({...style, opacity: true})
                }, 1000);
                var timeout = setTimeout(() => {
                    handleStatus("result")
                }, 2500);
            }

        } else {
            if (incorrect) {
                e.target.value = typing.slice(0, typing.length - 1)
            } else {
                setTyping(e.target.value)
                e.target.value = e.target.value.slice(0, e.target.value.length - 1)
            }
            setIncorrect(true)
            handleScore(false)
        }
    }

    function handlePlay() {
        console.log(sentence)
        setStyle({...style, shadow: true})
        var timeout = setTimeout(() => {
            setStyle({...style, shadow: false, scale: true})
            intervalRef.current = setInterval(() => {
                setTimer(timer => timer + 1)
            }, 1000);
        }, 500);
        
        var timeout = setTimeout(() => {
            clearInterval(intervalRef.current)
            setTimer(0)
            setStyle({...style, scale: false})
            setPlay(true)
            inputRef.current?.focus()
        }, 6000);
    }

    function handleShuffle() {
        if (!play) {
            const newWords = number.map(num => wordsArray[num + (Math.floor(Math.random() * 92))])
            setWords(newWords)
            setSentence(newWords.join(" "))
        }
    }

    useEffect(() => {
        if (play) {
            document.addEventListener("click", () => inputRef.current?.focus())
            intervalRef.current = setInterval(() => {
                setTimer(timer => timer + 1)
            }, 1000);
        }
    }, [play])

    return (
        <div className={`${style.opacity && "opacity-0"} text-center relative max-w-5xl animate-fadein transition duration-500 ease-in-out`}>
            <div className="flex w-[95%] px-5 py-2 items-center">
                <div className={`bg-indigo-600 mr-2 h-4`} style={{ width: `${(typingNum / sentence.length) * 100}%` }}></div>
                <span>
                    <svg xmlns="http://www.w3.org/2000/svg" height="42px" viewBox="0 -960 960 960" width="42px" fill="#4f39f6"><path d="M280-160q-50 0-85-35t-35-85H60l18-80h113q17-19 40-29.5t49-10.5q26 0 49 10.5t40 29.5h167l84-360H182l4-17q6-28 27.5-45.5T264-800h456l-37 160h117l120 160-40 200h-80q0 50-35 85t-85 35q-50 0-85-35t-35-85H400q0 50-35 85t-85 35Zm357-280h193l4-21-74-99h-95l-28 120Zm-19-273 2-7-84 360 2-7 34-146 46-200ZM20-427l20-80h220l-20 80H20Zm80-146 20-80h260l-20 80H100Zm180 333q17 0 28.5-11.5T320-280q0-17-11.5-28.5T280-320q-17 0-28.5 11.5T240-280q0 17 11.5 28.5T280-240Zm400 0q17 0 28.5-11.5T720-280q0-17-11.5-28.5T680-320q-17 0-28.5 11.5T640-280q0 17 11.5 28.5T680-240Z"/></svg>
                </span>
            </div>
            <div className="border-2 border-indigo-600 p-10 pr-16 relative">
                <div className="text-justify">
                    <span className="bg-indigo-600 text-slate-950">{incorrect ? sentence.slice(0,typing.length - 1) : sentence.slice(0,typing.length)}</span>
                    <span className="bg-red-600 text-slate-950">{incorrect && sentence.slice(typing.length - 1, typing.length)}</span>
                    {sentence.slice(typing.length,sentence.length)}
                </div>
                <div className={`${style.scale && "animate-center"} -top-3 -right-3 transition-all duration-500 ease-in-out absolute rounded-full border-2 border-indigo bg-gray-950 w-16 h-16 flex justify-center items-center text-4xl`}>{(!play && timer > 3) ? "GO" : timer}</div>
            </div>
            <div>
                <button className={`${style.shadow && "my-shadow"} transition duration-500 ease-in-out border-2 border-indigo-600 px-8 py-2 mt-8 mx-4 ${play ? "cursor-default opacity-0" : "cursor-pointer"} focus:outline-0`} onClick={handlePlay}>PLAY</button>
                <button className={`transition duration-500 ease-in-out border-2 border-indigo-600 px-8 py-2 mt-8 mx-4 ${play ? "cursor-default opacity-0" : "cursor-pointer"} focus:outline-0`} onClick={handleShuffle}>SHUFFLE</button>
            </div>
            <input className="fixed cursor-default left-1/2 -translate-x-1/2 bg-red-600 opacity-0" type="text" ref={inputRef} onChange={handleChange} />
        </div>
    )
}