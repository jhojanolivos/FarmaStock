package com.farmastock.app.features.inventario

import androidx.activity.compose.rememberLauncherForActivityResult
import androidx.activity.result.contract.ActivityResultContracts
import androidx.compose.foundation.horizontalScroll
import androidx.compose.foundation.layout.*
import androidx.compose.foundation.lazy.LazyColumn
import androidx.compose.foundation.lazy.items
import androidx.compose.foundation.rememberScrollState
import androidx.compose.foundation.verticalScroll
import androidx.compose.material3.*
import androidx.compose.runtime.*
import androidx.compose.ui.Modifier
import androidx.compose.ui.platform.LocalContext
import androidx.compose.ui.text.font.FontWeight
import androidx.compose.ui.unit.dp
import androidx.compose.ui.unit.sp
import com.farmastock.app.core.network.*
import com.farmastock.app.core.state.FarmaStore
import com.farmastock.app.core.ui.*
import org.json.JSONObject
import java.util.UUID

fun stockStatus(p:JSONObject):String=when {
    !p.active()->"Inactivo"
    p.num("disponible")<=p.num("stock_minimo")->"Stock bajo"
    else->"En stock"
}
private fun csvCell(value:String):String {
    val safe=if(value.trimStart().firstOrNull()?.let{it in listOf('=','+','-','@','\t','\r')}==true) "'"+value else value
    return "\""+safe.replace("\"","\"\"")+"\""
}
private fun inventoryCsv(rows:List<JSONObject>):String {
    val keys=listOf("codigo_barras","nombre","concentracion","presentacion","disponible","stock_minimo","vencido")
    return "\uFEFF"+ "Código,Medicamento,Concentración,Presentación,Disponible,Mínimo,Vencido,Estado\r\n"+
        rows.joinToString("\r\n"){p->(keys.map{csvCell(p.str(it))}+csvCell(stockStatus(p))).joinToString(",")}
}
@Composable fun InventoryScreen(store:FarmaStore,onHistory:(Int)->Unit) {
    val scope=rememberCoroutineScope()
    val context=LocalContext.current
    var search by remember {mutableStateOf("")}
    var filter by remember {mutableStateOf("Todos")}
    var selected by remember {mutableStateOf<JSONObject?>(null)}
    var dialog by remember {mutableStateOf("")}
    var csvContent by remember {mutableStateOf("")}
    val result=store.stock.filter { p->
        (p.str("nombre").contains(search,true)||p.str("codigo_barras").contains(search,true)) &&
            (filter=="Todos" || filter==stockStatus(p) || (filter=="Vencidos" && p.num("vencido")>0))
    }
    val export=rememberLauncherForActivityResult(ActivityResultContracts.CreateDocument("text/csv")){ uri->
        if(uri!=null) runCatching {
            val stream=context.contentResolver.openOutputStream(uri) ?: error("No se puede abrir el archivo")
            stream.use{it.write(csvContent.toByteArray(Charsets.UTF_8))}
        }.onSuccess{store.notice="CSV guardado"}.onFailure{store.error="No se pudo guardar el CSV"}
    }
    fun open(type:String,p:JSONObject?=null){store.error="";selected=p;dialog=type}
    fun close(){dialog="";selected=null;store.error=""}
    Column(Modifier.fillMaxSize(),verticalArrangement=Arrangement.spacedBy(10.dp)) {
        SectionTitle("Inventario","${result.size} de ${store.stock.size} medicamentos")
        OutlinedTextField(search,{search=it},label={Text("Buscar por medicamento o código")},singleLine=true,modifier=Modifier.fillMaxWidth())
        Row(Modifier.horizontalScroll(rememberScrollState()),horizontalArrangement=Arrangement.spacedBy(7.dp)) {
            listOf("Todos","En stock","Stock bajo","Vencidos","Inactivo").forEach { f->
                FilterChip(selected=filter==f,onClick={filter=f},label={Text(f)})
            }
        }
        Row(horizontalArrangement=Arrangement.spacedBy(8.dp)){
            if(store.manager) Button(onClick={open("new")},enabled=!store.busy){Text("Nuevo medicamento")}
            OutlinedButton(onClick={csvContent=inventoryCsv(result);export.launch("inventario-farmastock.csv")}){Text("Exportar CSV")}
        }
        if(result.isEmpty()) Empty("No hay medicamentos para esta búsqueda.")
        LazyColumn(Modifier.weight(1f),verticalArrangement=Arrangement.spacedBy(10.dp)){
            items(result,key={it.num("id")}){p->
                Panel {
                    Row(Modifier.fillMaxWidth(),horizontalArrangement=Arrangement.SpaceBetween) {
                        Text(p.str("codigo_barras"),fontSize=12.sp,color=Verde)
                        Text(stockStatus(p),color=if(stockStatus(p)=="En stock")Verde else Rojo,fontWeight=FontWeight.SemiBold)
                    }
                    Text(p.str("nombre"),fontWeight=FontWeight.Bold,fontSize=20.sp)
                    Text("${p.str("concentracion")} · ${p.str("presentacion")}",fontSize=13.sp)
                    Row(Modifier.fillMaxWidth(),horizontalArrangement=Arrangement.SpaceBetween) {
                        Text("Disponible\n${p.num("disponible")}",fontWeight=FontWeight.Bold,color=Verde)
                        Text("Mínimo\n${p.num("stock_minimo")}")
                        Text("Vencido\n${p.num("vencido")}",color=if(p.num("vencido")>0)Rojo else Verde)
                    }
                    Row(Modifier.horizontalScroll(rememberScrollState()),horizontalArrangement=Arrangement.spacedBy(6.dp)){
                        Button(onClick={open("entry",p)},enabled=p.active()&&!store.busy){Text("Entrada")}
                        OutlinedButton(onClick={open("exit",p)},enabled=p.active()&&!store.busy){Text("Salida")}
                        OutlinedButton(onClick={open("detail",p)}){Text("Más")}
                    }
                }
            }
        }
    }
    val p=selected
    val med=p?.let{item->store.medicines.find{it.num("id")==item.num("id")}}
    val categoryOptions=store.categories.map{Option(it.num("id").toString(),it.str("nombre"))}
    val supplierOptions=store.suppliers.map{Option(it.num("id").toString(),it.str("nombre"))}
    val productLots=store.lots.filter{it.num("medicamento_id")==p?.num("id")}
    val requestId=remember(dialog,p?.num("id")){UUID.randomUUID().toString()}
    when(dialog){
        "new","edit"->{
            val editing=dialog=="edit"
            val fields=listOf(
                Field("codigo_barras","Código de barras",med?.str("codigo_barras").orEmpty()),
                Field("nombre","Nombre",med?.str("nombre").orEmpty()),
                Field("principio_activo","Principio activo",med?.str("principio_activo").orEmpty()),
                Field("concentracion","Concentración",med?.str("concentracion").orEmpty()),
                Field("presentacion","Presentación",med?.str("presentacion").orEmpty()),
                Field("categoria_id","Categoría",med?.str("categoria_id").orEmpty(),options=categoryOptions),
                Field("stock_minimo","Stock mínimo",med?.str("stock_minimo")?:"0",numeric=true))
            FormDialog(if(editing)"Editar medicamento" else "Nuevo medicamento",fields,store,{close()}){v->
                val body=JSONObject().apply{v.forEach{(k,value)->put(k,if(k in listOf("categoria_id","stock_minimo"))value.toInt() else value.trim())}}
                store.run(scope){store.mutate(if(editing)"PUT" else "POST",if(editing)"/medicamentos/${p!!.num("id")}" else "/medicamentos",body){close()}}
            }
        }
        "detail"->if(p!=null) AlertDialog(onDismissRequest={close()},title={Text(p.str("nombre"))},
            text={Column(Modifier.heightIn(max=460.dp).verticalScroll(rememberScrollState()),verticalArrangement=Arrangement.spacedBy(8.dp)){
                Text("Lotes",fontWeight=FontWeight.Bold)
                if(productLots.isEmpty())Empty("Sin lotes registrados.")
                productLots.forEach{lot->
                    Text("${lot.str("numero_lote")} · ${lot.num("cantidad")} unidades\nVence: ${lot.str("fecha_vencimiento").take(10)}")
                    HorizontalDivider()
                }
                OutlinedButton(onClick={close();onHistory(p.num("id"))},modifier=Modifier.fillMaxWidth()){Text("Ver historial")}
                if(store.manager){
                    OutlinedButton(onClick={dialog="edit"},modifier=Modifier.fillMaxWidth(),enabled=med!=null){Text("Editar")}
                    OutlinedButton(onClick={dialog="loss"},modifier=Modifier.fillMaxWidth(),enabled=productLots.any{it.num("cantidad")>0}){Text("Registrar baja")}
                    OutlinedButton(onClick={dialog="state"},modifier=Modifier.fillMaxWidth()){Text(if(p.active())"Inactivar medicamento" else "Activar medicamento")}
                }
            }},
            confirmButton={TextButton(onClick={close()}){Text("Cerrar")}})
        "entry","exit","loss"->if(p!=null){
            val fields=when(dialog){
                "entry"->listOf(Field("proveedor_id","Proveedor",options=supplierOptions),
                    Field("numero_lote","Número de lote"),Field("fecha_vencimiento","Vencimiento (AAAA-MM-DD)"),
                    Field("cantidad","Cantidad",numeric=true))
                "exit"->listOf(Field("cantidad","Cantidad",numeric=true),Field("motivo","Motivo (opcional)",required=false))
                else->listOf(Field("lote_id","Lote",options=productLots.filter{it.num("cantidad")>0}.map{Option(it.num("id").toString(),"${it.str("numero_lote")} · ${it.num("cantidad")} uds.")}),
                    Field("cantidad","Cantidad",numeric=true),Field("motivo","Motivo de baja"))
            }
            val path=when(dialog){"entry"->"/entradas";"exit"->"/salidas";else->"/bajas"}
            val title=when(dialog){"entry"->"Entrada";"exit"->"Salida FEFO";else->"Baja"}
            FormDialog("$title · ${p.str("nombre")}",fields,store,{close()}){v->
                val body=json("medicamento_id" to p.num("id"),"solicitud_id" to requestId)
                v.forEach{(k,value)->if(value.isNotBlank())body.put(k,if(k in listOf("cantidad","proveedor_id","lote_id"))value.toInt() else value.trim())}
                store.run(scope){store.mutate("POST",path,body){close()}}
            }
        }
        "state"->if(p!=null) AlertDialog(onDismissRequest={if(!store.busy)close()},
            title={Text(if(p.active())"Inactivar medicamento" else "Activar medicamento")},
            text={Text("¿Confirmas el cambio de estado de ${p.str("nombre")}?")},
            confirmButton={Button(onClick={store.run(scope){store.mutate("PATCH","/medicamentos/${p.num("id")}/estado",json("activo" to !p.active())){close()}}},enabled=!store.busy){Text("Confirmar")}},
            dismissButton={TextButton(onClick={close()},enabled=!store.busy){Text("Cancelar")}})
    }
}
