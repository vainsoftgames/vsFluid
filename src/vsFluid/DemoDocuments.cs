using System.Net;
using VsFluid.Core;

namespace VsFluid;

public static class DemoDocuments
{
    public const string Mission = """
    <!doctype html><html><head><meta charset="utf-8"><meta http-equiv="Content-Security-Policy" content="default-src 'none'; style-src 'unsafe-inline'; script-src 'unsafe-inline'; form-action 'none'; base-uri 'none'"><title>MCP Test Form</title>
    <style>body{font:17px system-ui;background:#edf8ff;color:#14324b;max-width:600px;margin:70px auto;padding:30px}label{display:block;margin:20px 0}input,select,button{font:inherit;padding:10px;border:1px solid #abc;border-radius:8px}button{background:#176ee9;color:white}</style></head>
    <body><h1>Agent mission control</h1><p>This offline form makes no network requests.</p><form id="mission"><label>Mission name <input name="name" required maxlength="100"></label><label>Depth <select name="depth"><option>Quick look</option><option>Deep dive</option></select></label><button>Launch mission</button></form><p id="result" aria-live="polite">Awaiting a mission.</p>
    <script>document.querySelector('form').addEventListener('submit',e=>{e.preventDefault();document.querySelector('#result').textContent='Ready: '+e.target.elements.name.value+' · '+e.target.elements.depth.value;});</script></body></html>
    """;

    public static string Alpine(ReviewSet reviews)
    {
        // Export is assembled only from accepted proposals. No runtime dependencies or network resources.
        var sky = reviews.Accepted("Rae") ? "<rect width='1000' height='700' fill='url(#sky)'/><circle cx='740' cy='170' r='76' fill='#fff0c7'/>" : "";
        var mountains = reviews.Accepted("Ivo") ? "<path d='M0 440L170 180 350 390 580 160 820 390 1000 230V700H0Z' fill='#b57c98'/><path d='M0 530L280 280 480 490 720 300 1000 510V700H0Z' fill='#655d86'/><path d='M0 600L180 460 470 600 700 470 1000 560V700H0Z' fill='#294c60'/>" : "";
        var cable = reviews.Accepted("Mira") ? "<path d='M0 130L1000 360M0 138L1000 368' stroke='#223b48' stroke-width='3'/><path d='M640 280V320' stroke='#223b48' stroke-width='6'/><rect x='605' y='320' width='74' height='65' rx='12' fill='#dd574d'/><rect x='614' y='328' width='56' height='25' rx='5' fill='#fff3da'/>" : "";
        var trees = reviews.Accepted("Kit") ? "<path d='M0 700V500L35 430 70 500H50L90 560H70L120 640H90V700M860 700V530L900 450 940 530H920L960 600H940L990 680H960V700Z' fill='#0b303b'/>" : "";
        var content = reviews.Accepted("Sol") ? "<main><small>THE MOUNTAINS ARE CALLING</small><h1>Alpine light.</h1><p>A little higher.<br>A little closer to yourself.</p><button id='explore'>Find your next adventure ↗</button><p id='trail' hidden>Sunrise ridge · 4.2 km · A fresh perspective awaits.</p></main><script>document.querySelector('#explore').onclick=()=>{document.querySelector('#trail').hidden=false;};</script>" : "";
        return """
        <!doctype html><html lang="en"><head><meta charset="utf-8"><meta name="viewport" content="width=device-width,initial-scale=1"><meta http-equiv="Content-Security-Policy" content="default-src 'none'; style-src 'unsafe-inline'; script-src 'unsafe-inline'; base-uri 'none'; form-action 'none'"><title>Alpine light · vsFluid</title><style>*{box-sizing:border-box}body{margin:0;background:#f5e9de;color:#fff;font-family:system-ui}svg{position:fixed;inset:0;width:100%;height:100%;object-fit:cover}main{position:relative;padding:12vh 9vw;max-width:650px;text-shadow:0 2px 12px #29304755}h1{font-size:clamp(52px,8vw,110px);letter-spacing:-5px;line-height:1.05;margin:24px 0}small{letter-spacing:3px}p{font-size:22px;line-height:1.6}button{background:#90f6dd;color:#092e36;border:0;border-radius:12px;padding:16px 24px;font-size:16px;font-weight:600;cursor:pointer}</style></head><body><svg viewBox="0 0 1000 700" preserveAspectRatio="xMidYMid slice" aria-label="Layered alpine landscape"><defs><linearGradient id="sky" x2="0" y2="1"><stop stop-color="#e6b2a8"/><stop offset="1" stop-color="#f9d7b1"/></linearGradient></defs>
        """ + sky + mountains + cable + trees + "</svg>" + content + "</body></html>";
    }
}
