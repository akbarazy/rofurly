import { useState } from "react"

type MenuProps = {
    handleStatus: (status: string) => void
}

export default function Menu({handleStatus}: MenuProps) {
    const [style, setStyle] = useState({opacity: false, shadow: false})

    function handleClick() {
        setStyle({...style, shadow: true})
        var timeout = setTimeout(() => {
            setStyle({opacity: true, shadow: false})
        }, 500);
        var timeout = setTimeout(() => {
            handleStatus("playing")
        }, 1500);
    }

    return (
        <div className={`${style.opacity && "opacity-0"} animate-fadein text-center transition duration-500 ease-in-out`}>
            <h1 className="text-[6rem] font-bold -mb-3">TYPING SPEED</h1>
            <p><span className="text-slate-950 bg-indigo-600 px-2">Coding & Design</span> By Axozic</p>
            <button className={`${style.shadow && "my-shadow"} transition duration-500 ease-in-out border-2 border-indigo-600 px-8 py-2 mt-8 cursor-pointer focus:outline-0`} onClick={handleClick}>PLAY</button>
        </div>
    )
}