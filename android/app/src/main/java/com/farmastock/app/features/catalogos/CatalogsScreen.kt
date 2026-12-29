package com.farmastock.app.features.catalogos

import androidx.compose.foundation.layout.*
import androidx.compose.foundation.lazy.LazyColumn
import androidx.compose.foundation.lazy.items
import androidx.compose.material3.*
import androidx.compose.runtime.*
import androidx.compose.ui.Modifier
import androidx.compose.ui.text.font.FontWeight
import androidx.compose.ui.unit.dp
import com.farmastock.app.core.network.*
import com.farmastock.app.core.state.FarmaStore
import com.farmastock.app.core.ui.*
import org.json.JSONObject

@Composable fun CatalogsScreen(store:FarmaStore){
    val scope=rememberCoroutineScope()
    var providers by remember{mutableStateOf(false)}
    var open by remember{mutableStateOf(false)}
    var selected by remember{mutableStateOf<JSONObject?>(null)}
    var search by remember{mutableStateOf("")}
    val list=(if(providers)store.suppliers else store.categories).filter{it.str("nombre").contains(search,true)||it.str("nit").contains(search,true)}
    fun launch(item:JSONObject?){store.error="";selected=item;open=true}
    fun close(){open=false;selected=null;store.error=""}
    Column(Modifier.fillMaxSize(),verticalArrangement=Arrangement.spacedBy(12.dp)){
        SectionTitle("Catálogos")
        Row(horizontalArrangement=Arrangement.spacedBy(8.dp)){
            FilterChip(selected=!providers,onClick={providers=false;search=""},label={Text("Categorías")})
            FilterChip(selected=providers,onClick={providers=true;search=""},label={Text("Proveedores")})
        }
        OutlinedTextField(search,{search=it},label={Text("Buscar")},singleLine=true,modifier=Modifier.fillMaxWidth())
        if(store.manager)Button(onClick={launch(null)},enabled=!store.busy){Text(if(providers)"Nuevo proveedor" else "Nueva categoría")}
        if(list.isEmpty())Empty("No hay registros.")
        LazyColumn(Modifier.weight(1f),verticalArrangement=Arrangement.spacedBy(9.dp)){
            items(list,key={it.num("id")}){p->Panel{
                Text(p.str("nombre"),fontWeight=FontWeight.Bold)
                if(providers){Text("NIT: ${p.str("nit")}");if(p.str("telefono").isNotBlank())Text("Teléfono: ${p.str("telefono")}")}
                if(store.manager)TextButton(onClick={launch(p)},enabled=!store.busy){Text("Editar")}
            }}
        }
    }
    if(open){
        val p=selected
        val fields=listOf(Field("nombre","Nombre",p?.str("nombre").orEmpty()))+
            if(providers)listOf(Field("nit","NIT",p?.str("nit").orEmpty()),Field("telefono","Teléfono",p?.str("telefono").orEmpty(),required=false))else emptyList()
        FormDialog(if(p==null)"Nuevo registro" else "Editar registro",fields,store,{close()}){v->
            val body=json("nombre" to v["nombre"]!!.trim())
            if(providers){body.put("nit",v["nit"]!!.trim());body.put("telefono",v["telefono"]!!.trim().takeIf{it.isNotBlank()}?:JSONObject.NULL)}
            val path=if(providers)"/proveedores" else "/categorias"
            store.run(scope){store.mutate(if(p==null)"POST" else "PUT",path+(p?.let{"/${it.num("id")}"}?:""),body){close()}}
        }
    }
}
