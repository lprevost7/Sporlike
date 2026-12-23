shader_type spatial;
uniform float air = 0.; uniform float sea = 0.; uniform float life = 0.; uniform float lights = 0.;
uniform vec4 low : source_color = vec4(.45,.25,.18,1.);
uniform vec4 high : source_color = vec4(.75,.55,.4,1.);
uniform float seed = 0.; uniform float home = 0.;
varying vec3 p;
float hash(vec3 q){ return fract(sin(dot(q,vec3(12.98,78.23,37.71)))*43758.5453); }
float noise(vec3 q){ vec3 i=floor(q),f=fract(q); f=f*f*(3.-2.*f);
	return mix(mix(mix(hash(i),hash(i+vec3(1,0,0)),f.x),mix(hash(i+vec3(0,1,0)),hash(i+vec3(1,1,0)),f.x),f.y),
	mix(mix(hash(i+vec3(0,0,1)),hash(i+vec3(1,0,1)),f.x),mix(hash(i+vec3(0,1,1)),hash(i+vec3(1,1,1)),f.x),f.y),f.z); }
float fbm(vec3 q){ return noise(q)*.5+noise(q*2.1)*.25+noise(q*4.3)*.14+noise(q*9.1)*.07+noise(q*21.)*.04; }
void vertex(){ p=normalize(VERTEX); }
void fragment(){
	vec3 q=p*2.4+seed*11.3;
	float e=fbm(q+fbm(q*1.7)*.6);
	float level=mix(.0,.5,sea);
	if(home>.5) e*=smoothstep(.991,.975,p.y);  // l’île réelle occupe le pôle
	float crater=smoothstep(.16,.0,abs(noise(q*5.)-.5))*.10;
	vec3 land=mix(low.rgb,high.rgb,smoothstep(.3,.7,e)-crater);
	vec3 green=mix(vec3(.10,.30,.06),vec3(.36,.46,.12),noise(q*6.));
	land=mix(land,green,life*smoothstep(.85,.35,abs(p.y))*smoothstep(.75,.45,e));
	land=mix(land,vec3(.92,.95,1.),smoothstep(.82,.92,abs(p.y)+e*.1)*sea*(1.-home));
	float wet=smoothstep(level+.01,level-.01,e)*step(.02,sea);
	vec3 c=mix(land,mix(vec3(.01,.07,.18),vec3(.03,.32,.36),smoothstep(level-.12,level,e)),wet);
	float cloud=smoothstep(.50,.68,fbm(p*4.+vec3(TIME*.006,0.,seed)))*air;
	if(home>.5) cloud*=smoothstep(.985,.96,p.y);
	c=mix(c,vec3(.95),cloud*.85);
	ALBEDO=c; ROUGHNESS=mix(.95,.25,wet*(1.-cloud)); SPECULAR=.3;
	float dotv=1.-clamp(dot(NORMAL,VIEW),0.,1.);
	EMISSION=vec3(.25,.55,.95)*pow(dotv,3.)*air*.45;
	EMISSION+=vec3(1.,.75,.35)*step(.80,noise(p*60.+seed))*lights*(1.-wet)*step(.45,noise(p*7.+seed))*.9;
}
