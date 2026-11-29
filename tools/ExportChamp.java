import java.awt.*;
import java.awt.geom.*;
import java.awt.image.*;
import java.io.*;
import javax.imageio.ImageIO;
import com.badlogic.gdx.files.FileHandle;
import com.badlogic.gdx.graphics.*;
import com.badlogic.gdx.graphics.g2d.*;
import com.esotericsoftware.spine.*;
import com.esotericsoftware.spine.attachments.*;

// Local conversion tool: uses the installed STS1 runtime to bake its original animations.
public class ExportChamp {
 static class SizeTexture extends Texture {
  int w,h;
  SizeTexture(){super((TextureData)null);}
  public int getWidth(){return w;} public int getHeight(){return h;}
 }
 static BufferedImage texture;
 static int W=640,H=512,FPS=30;
 static double SCALE=1,OX=320,OY=488;
 static void triangle(Graphics2D g,float[] v,int a,int b,int c) throws Exception {
  a*=5;b*=5;c*=5;
  double[] x={v[a+3]*texture.getWidth(),v[b+3]*texture.getWidth(),v[c+3]*texture.getWidth()};
  double[] y={v[a+4]*texture.getHeight(),v[b+4]*texture.getHeight(),v[c+4]*texture.getHeight()};
  AffineTransform source=new AffineTransform(x[1]-x[0],y[1]-y[0],x[2]-x[0],y[2]-y[0],x[0],y[0]);
  AffineTransform target=new AffineTransform((v[b]-v[a])*SCALE,(v[a+1]-v[b+1])*SCALE,(v[c]-v[a])*SCALE,(v[a+1]-v[c+1])*SCALE,OX+v[a]*SCALE,OY-v[a+1]*SCALE);
  try{target.concatenate(source.createInverse());}catch(NoninvertibleTransformException e){return;}
  Path2D path=new Path2D.Double();path.moveTo(OX+v[a]*SCALE,OY-v[a+1]*SCALE);path.lineTo(OX+v[b]*SCALE,OY-v[b+1]*SCALE);path.lineTo(OX+v[c]*SCALE,OY-v[c+1]*SCALE);path.closePath();
  Graphics2D draw=(Graphics2D)g.create();draw.clip(path);draw.drawImage(texture,target,null);draw.dispose();
 }
 public static void main(String[] args)throws Exception {
  File root=new File(args[0]),out=new File(args[1]);out.mkdirs();
  if(args.length>3){W=384;H=448;FPS=20;}
  texture=ImageIO.read(new File(root,args.length>2?args[2]:"Champ.png"));
  var unsafeClass=Class.forName("sun.misc.Unsafe");
  var field=unsafeClass.getDeclaredField("theUnsafe");field.setAccessible(true);
  var unsafe=field.get(null);
  SizeTexture fake=(SizeTexture)unsafeClass.getMethod("allocateInstance",Class.class).invoke(unsafe,SizeTexture.class);fake.w=texture.getWidth();fake.h=texture.getHeight();
  TextureAtlas atlas=new TextureAtlas();
  var data=new TextureAtlas.TextureAtlasData(new FileHandle(new File(root,"skeleton.atlas")),new FileHandle(root),false);
  for(var r:data.getRegions()){
   var a=new TextureAtlas.AtlasRegion(fake,r.left,r.top,r.rotate?r.height:r.width,r.rotate?r.width:r.height);
   a.name=r.name;a.rotate=r.rotate;a.offsetX=r.offsetX;a.offsetY=r.offsetY;a.originalWidth=r.originalWidth;a.originalHeight=r.originalHeight;
   atlas.getRegions().add(a);
  }
  SkeletonData skeletonData=new SkeletonJson(atlas).readSkeletonData(new FileHandle(new File(root,"skeleton.json")));
  double minX=Double.POSITIVE_INFINITY,minY=minX,maxX=Double.NEGATIVE_INFINITY,maxY=maxX;
  for(var animation:skeletonData.getAnimations())for(float time=0;time<=animation.getDuration();time+=1f/FPS){
   Skeleton s=new Skeleton(skeletonData);animation.apply(s,0,time,false,null);s.updateWorldTransform();
   for(Slot slot:s.getDrawOrder()){
    var a=slot.getAttachment();float[] v=a instanceof RegionAttachment?((RegionAttachment)a).updateWorldVertices(slot,false):a instanceof MeshAttachment?((MeshAttachment)a).updateWorldVertices(slot,false):null;
    if(v==null)continue;for(int i=0;i<v.length;i+=5){minX=Math.min(minX,v[i]);maxX=Math.max(maxX,v[i]);minY=Math.min(minY,v[i+1]);maxY=Math.max(maxY,v[i+1]);}
   }
  }
  SCALE=Math.min(1,Math.min((W-32)/(maxX-minX),(H-48)/(maxY-minY)));OX=(W-(maxX-minX)*SCALE)/2-minX*SCALE;OY=H-24+minY*SCALE;
  StringBuilder metadata=new StringBuilder("{\"_width\":"+W+",\"_height\":"+H+",\"_fps\":"+FPS+",\"_origin_x\":"+Math.round(OX)+",\"_origin_y\":"+Math.round(OY));
  for(com.esotericsoftware.spine.Animation animation:skeletonData.getAnimations()){
   String name=animation.getName();int frames=(int)Math.ceil(animation.getDuration()*FPS)+1;
   metadata.append(',');metadata.append('"').append(name).append("\":").append(frames);
   int columns=8,rows=(frames+columns-1)/columns;
   BufferedImage sheet=new BufferedImage(W*columns,H*rows,BufferedImage.TYPE_INT_ARGB);
   for(int f=0;f<frames;f++){
    Skeleton skeleton=new Skeleton(skeletonData);animation.apply(skeleton,0,Math.min(f/(float)FPS,animation.getDuration()),false,null);skeleton.updateWorldTransform();
    Graphics2D g=sheet.createGraphics();g.translate((f%columns)*W,(f/columns)*H);g.clipRect(0,0,W,H);g.setRenderingHint(RenderingHints.KEY_INTERPOLATION,RenderingHints.VALUE_INTERPOLATION_BILINEAR);
    for(Slot slot:skeleton.getDrawOrder()){
     Attachment a=slot.getAttachment();float[] vertices;short[] indices;
     if(a instanceof RegionAttachment){vertices=((RegionAttachment)a).updateWorldVertices(slot,false);indices=new short[]{0,1,2,2,3,0};}
     else if(a instanceof MeshAttachment){vertices=((MeshAttachment)a).updateWorldVertices(slot,false);indices=((MeshAttachment)a).getTriangles();}
     else continue;
     for(int i=0;i<indices.length;i+=3)triangle(g,vertices,indices[i],indices[i+1],indices[i+2]);
    }g.dispose();
   }
   ImageIO.write(sheet,"png",new File(out,name+".png"));
   System.out.println(name+" frames="+frames+" duration="+animation.getDuration());
   if(name.equalsIgnoreCase("Idle"))ImageIO.write(sheet.getSubimage(0,0,W,H),"png",new File(out,"preview.png"));
  }
  metadata.append('}');java.nio.file.Files.writeString(new File(out,"clips.json").toPath(),metadata.toString());
 }
}
